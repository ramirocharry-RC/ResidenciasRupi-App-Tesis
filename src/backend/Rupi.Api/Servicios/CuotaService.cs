using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>HU07a (generar la cuota mensual) y HU08 (concepto automático). Una cuota por residente y período (índice único
/// ux_fee_resident_period_cuota); solo residentes activos con cama vigente. Vence el día 10 (Ramiro, 13/12); la excepción
/// se hace editando el vencimiento de esa cuota. Cada alta y cada edición deja su fila en audit_log.</summary>
public class CuotaService(RupiDbContext db)
{
    public const int DiaDeVencimiento = 10;
    private static readonly string[] Meses = ["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"];

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
    private static string Mes(DateOnly p) => p.ToString("MM/yyyy", CultureInfo.InvariantCulture);
    /// <summary>HU08: "Alquiler mensual / Septiembre".</summary>
    public static string Concepto(DateOnly periodo) => $"Alquiler mensual / {Meses[periodo.Month - 1]}";

    /// <summary>Cuotas del mes, ordenadas por apellido, nombre e id; la búsqueda ignora tildes y mayúsculas y trata % y _ como texto.</summary>
    public async Task<ListaPaginada<object>> Listar(DateOnly cualquierDiaDelMes, int pagina, int tamano, string? buscar)
    {
        var periodo = new DateOnly(cualquierDiaDelMes.Year, cualquierDiaDelMes.Month, 1);
        var q = from f in db.CuotasMensuales.AsNoTracking() where f.Period == periodo
                join r in db.Residentes.AsNoTracking() on f.ResidentId equals r.Id
                select new { f, r };
        var patron = Paginacion.Patron(buscar);
        if (patron is not null)
            q = q.Where(x => EF.Functions.ILike(EF.Functions.Unaccent(x.r.FirstName), EF.Functions.Unaccent(patron), "\\") || EF.Functions.ILike(EF.Functions.Unaccent(x.r.LastName), EF.Functions.Unaccent(patron), "\\")
                || EF.Functions.ILike(EF.Functions.Unaccent(x.r.FirstName + " " + x.r.LastName), EF.Functions.Unaccent(patron), "\\") || EF.Functions.ILike(EF.Functions.Unaccent(x.r.LastName + " " + x.r.FirstName), EF.Functions.Unaccent(patron), "\\"));
        return await Paginacion.Paginar(q.OrderBy(x => EF.Functions.Unaccent(x.r.LastName).ToLower()).ThenBy(x => EF.Functions.Unaccent(x.r.FirstName).ToLower()).ThenBy(x => x.f.Id),
            x => (object)new { id = x.f.Id, residentId = x.r.Id, residentName = x.r.LastName + ", " + x.r.FirstName, concept = x.f.Concept, conceptType = x.f.ConceptType,
                amount = x.f.Amount, dueDate = x.f.DueDate, period = x.f.Period, status = x.f.Status }, pagina, tamano);
    }

    public async Task<Resultado> Generar(int actorId, DateOnly cualquierDiaDelMes)
    {
        var periodo = new DateOnly(cualquierDiaDelMes.Year, cualquierDiaDelMes.Month, 1);
        await using var tx = await db.Database.BeginTransactionAsync();
        // Dos generaciones simultáneas del mismo mes se serializan: la segunda ve lo que creó la primera.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext({0}))", $"monthly_fees.{periodo:yyyy-MM}");

        var conCama = await (from r in db.Residentes.AsNoTracking()
                             where r.IsActive
                             join a in db.AsignacionesDeCama.AsNoTracking() on r.Id equals a.ResidentId
                             where a.EndDate == null
                             join c in db.Camas.AsNoTracking() on a.BedId equals c.Id
                             join h in db.Habitaciones.AsNoTracking() on c.RoomId equals h.Id
                             select new { r.Id, r.MonthlyFeeAmount, h.BusinessUnitId }).ToListAsync();
        var sinCama = await db.Residentes.AsNoTracking().CountAsync(r => r.IsActive && !db.AsignacionesDeCama.Any(a => a.ResidentId == r.Id && a.EndDate == null));
        var yaTienen = (await db.CuotasMensuales.AsNoTracking().Where(f => f.Period == periodo && f.ConceptType == "cuota").Select(f => f.ResidentId).ToListAsync()).ToHashSet();

        var nuevas = conCama.Where(x => !yaTienen.Contains(x.Id)).ToList();
        var vence = new DateOnly(periodo.Year, periodo.Month, DiaDeVencimiento);
        var cuotas = nuevas.Select(x => new CuotaMensual
        {
            ResidentId = x.Id, Period = periodo, DueDate = vence, Concept = Concepto(periodo), ConceptType = "cuota", Amount = x.MonthlyFeeAmount, Status = "pendiente"
        }).ToList();
        db.CuotasMensuales.AddRange(cuotas);
        await db.SaveChangesAsync();
        for (var i = 0; i < cuotas.Count; i++)
            db.Auditoria.Add(new RegistroAuditoria
            {
                UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "monthly_fees", RecordId = cuotas[i].Id,
                BusinessUnitId = nuevas[i].BusinessUnitId,
                Detail = JsonSerializer.Serialize(new { periodo = Mes(periodo), residente = cuotas[i].ResidentId, importe = cuotas[i].Amount, vence })
            });
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var yaExistian = conCama.Count - nuevas.Count;
        var mensaje = cuotas.Count == 0
            ? $"No se creó ninguna cuota de {Mes(periodo)}: " + (conCama.Count == 0 ? "no hay residentes con cama" : "ya estaban generadas")
            : $"Se generaron {cuotas.Count} cuotas de {Mes(periodo)}" + (yaExistian > 0 ? $" ({yaExistian} ya existían)" : "")
              + (sinCama > 0 ? $"; {sinCama} residentes sin cama no tienen cuota" : "");
        return new Resultado(200, new { creadas = cuotas.Count, yaExistian, sinCama, periodo = periodo.ToString("yyyy-MM-dd"), mensaje });
    }

    public async Task<Resultado> Editar(int actorId, int id, DateOnly vence, string concepto)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT id FROM monthly_fees WHERE id = {0} FOR UPDATE", id);
        var f = await db.CuotasMensuales.FirstOrDefaultAsync(x => x.Id == id);
        if (f is null) return new Resultado(404, new { mensaje = "La cuota no existe" });
        if (f.Status != "pendiente") return new Resultado(409, new { mensaje = "La cuota ya está pagada: no se puede editar" });
        // La base exige vencimiento >= período (ck_fee_due_after_period): se avisa antes, en español, y no como error 500.
        if (vence < f.Period)
            return new Resultado(400, new { mensaje = $"El vencimiento no puede ser anterior al período ({Mes(f.Period)})", errores = new[] { new { campo = "dueDate", mensaje = $"El vencimiento no puede ser anterior al período ({Mes(f.Period)})" } } });
        concepto = concepto.Trim();
        // Sin cambios: no se escribe nada en el historial.
        if (f.DueDate == vence && f.Concept == concepto)
            return new Resultado(200, new { id = f.Id, mensaje = $"La cuota de {Mes(f.Period)} ya tenía esos datos" });
        var antes = new { vence = f.DueDate, concepto = f.Concept };
        f.DueDate = vence;
        f.Concept = concepto;
        await db.SaveChangesAsync();
        var unidad = await (from a in db.AsignacionesDeCama.AsNoTracking() where a.ResidentId == f.ResidentId && a.EndDate == null
                            join c in db.Camas.AsNoTracking() on a.BedId equals c.Id
                            join h in db.Habitaciones.AsNoTracking() on c.RoomId equals h.Id select (int?)h.BusinessUnitId).FirstOrDefaultAsync();
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "modificar", TableName = "monthly_fees", RecordId = f.Id, BusinessUnitId = unidad,
            Detail = JsonSerializer.Serialize(new { antes, despues = new { vence, concepto = f.Concept } })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(200, new { id = f.Id, mensaje = $"Se corrigió la cuota de {Mes(f.Period)}" });
    }
}
