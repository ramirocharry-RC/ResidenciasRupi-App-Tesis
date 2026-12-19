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

    private static string Pesos(decimal v) => v.ToString("#,##0.00", new NumberFormatInfo { NumberDecimalSeparator = ",", NumberGroupSeparator = "." });

    /// <summary>HU02b CA4 (reporte 13): residentes activos con la cuota actual indicada, ordenados por apellido y nombre sin tildes.</summary>
    public async Task<object> VistaPreviaEnBloque(decimal actual, DateOnly? periodo, int pagina, int tamano)
    {
        var lista = await Paginacion.Paginar(db.Residentes.AsNoTracking().Where(r => r.IsActive && r.MonthlyFeeAmount == actual)
                .OrderBy(r => EF.Functions.Unaccent(r.LastName).ToLower()).ThenBy(r => EF.Functions.Unaccent(r.FirstName).ToLower()).ThenBy(r => r.Id),
            r => (object)new { id = r.Id, residentName = r.LastName + ", " + r.FirstName, monthlyFeeAmount = r.MonthlyFeeAmount }, pagina, tamano);
        // Todos los ids del conjunto (no solo la página): son la confirmación que se devuelve al actualizar.
        var ids = await db.Residentes.AsNoTracking().Where(r => r.IsActive && r.MonthlyFeeAmount == actual).OrderBy(r => r.Id).Select(r => r.Id).ToListAsync();
        // Con período: cuántas cuotas pendientes de ese mes se actualizarían (las de esos residentes).
        int? pendientes = periodo is null ? null : await db.CuotasMensuales.AsNoTracking().CountAsync(f => f.Period == periodo && f.ConceptType == "cuota" && f.Status == "pendiente" && f.Amount == actual && ids.Contains(f.ResidentId));
        return new { items = lista.Items, total = lista.Total, pagina = lista.Pagina, tamano = lista.Tamano, ids, cuotasPendientes = pendientes };
    }

    /// <summary>HU02b CA1, CA2 y CA5: cambia la cuota de la ficha de los residentes activos con el valor actual y las cuotas PENDIENTES del mes elegido
    /// (decidido 18/12); otros meses y las pagadas no cambian. Si una cuota ya tiene cobranza aplicada por más que el valor nuevo se rechaza todo; si es igual, queda pagada. Una sola transacción, un bloqueo para todo el lote y un
    /// registro en el historial por residente. La confirmación es el conjunto de ids visto en el listado previo: si no es exactamente ese, se rechaza.</summary>
    public async Task<Resultado> ActualizarEnBloque(int actorId, decimal actual, decimal nuevo, int[] esperados, DateOnly periodo)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // Dos lotes simultáneos se serializan: el segundo ve lo que dejó el primero.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext({0}))", "residents.fee_bulk_update");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM residents WHERE is_active AND monthly_fee_amount = {actual} ORDER BY id FOR UPDATE");
        var afectados = await db.Residentes.Where(r => r.IsActive && r.MonthlyFeeAmount == actual).OrderBy(r => r.Id).ToListAsync();
        if (afectados.Count == 0)
            return new Resultado(409, new { mensaje = $"No hay residentes activos con la cuota de $ {Pesos(actual)}: volvé a pedir el listado" });
        if (!afectados.Select(r => r.Id).OrderBy(i => i).SequenceEqual(esperados.OrderBy(i => i)))
            return new Resultado(409, new { mensaje = $"La lista cambió: no son los mismos residentes que viste en el listado (ahora hay {afectados.Count} activos con la cuota de $ {Pesos(actual)}). Volvé a pedir el listado" });

        var ids = afectados.Select(r => r.Id).ToList();
        var unidades = await (from a in db.AsignacionesDeCama.AsNoTracking() where a.EndDate == null && ids.Contains(a.ResidentId)
                              join c in db.Camas.AsNoTracking() on a.BedId equals c.Id
                              join h in db.Habitaciones.AsNoTracking() on c.RoomId equals h.Id
                              select new { a.ResidentId, h.BusinessUnitId }).ToDictionaryAsync(x => x.ResidentId, x => (int?)x.BusinessUnitId);
        // Cuotas pendientes del mes elegido de esos residentes (decidido 18/12): otros meses, las pagadas y las que tienen otro importe que el actual no cambian.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM monthly_fees WHERE period = {periodo} AND concept_type = 'cuota' AND status = 'pendiente' AND amount = {actual} AND resident_id = ANY({ids.ToArray()}) ORDER BY id FOR UPDATE");
        var cuotasDelMes = await db.CuotasMensuales.Where(f => f.Period == periodo && f.ConceptType == "cuota" && f.Status == "pendiente" && f.Amount == actual && ids.Contains(f.ResidentId)).OrderBy(f => f.Id).ToListAsync();
        var idsCuotas = cuotasDelMes.Select(f => f.Id).ToList();
        var aplicado = await db.AplicacionesPago.AsNoTracking().Where(a => idsCuotas.Contains(a.MonthlyFeeId)).GroupBy(a => a.MonthlyFeeId)
            .Select(g => new { g.Key, Total = g.Sum(a => a.AppliedAmount) }).ToDictionaryAsync(x => x.Key, x => x.Total);
        var pasadas = cuotasDelMes.Count(f => aplicado.GetValueOrDefault(f.Id) > nuevo);
        if (pasadas > 0)
            return new Resultado(409, new { mensaje = $"No se actualizó nada: {pasadas} {(pasadas == 1 ? "cuota" : "cuotas")} de {Mes(periodo)} {(pasadas == 1 ? "tiene" : "tienen")} cobranza aplicada por más que el valor nuevo de $ {Pesos(nuevo)}. Revisalas antes de actualizar" });
        foreach (var f in cuotasDelMes)
        {
            var antes = f.Amount;
            var antesEstado = f.Status;
            f.Amount = nuevo;
            if (aplicado.GetValueOrDefault(f.Id) == nuevo) f.Status = "pagada";
            db.Auditoria.Add(new RegistroAuditoria
            {
                UserId = actorId, ActionAt = Ahora(), Action = "modificar", TableName = "monthly_fees", RecordId = f.Id,
                BusinessUnitId = unidades.GetValueOrDefault(f.ResidentId),
                Detail = JsonSerializer.Serialize(new { antes = new { amount = antes, status = antesEstado }, despues = new { amount = f.Amount, status = f.Status }, lote = true })
            });
        }
        foreach (var r in afectados)
        {
            r.MonthlyFeeAmount = nuevo;
            db.Auditoria.Add(new RegistroAuditoria
            {
                UserId = actorId, ActionAt = Ahora(), Action = "modificar", TableName = "residents", RecordId = r.Id,
                BusinessUnitId = unidades.GetValueOrDefault(r.Id),
                Detail = JsonSerializer.Serialize(new { antes = new { monthly_fee_amount = actual }, despues = new { monthly_fee_amount = nuevo }, lote = true })
            });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(200, new
        {
            actualizados = afectados.Count,
            cuotasActualizadas = cuotasDelMes.Count,
            mensaje = $"Se actualizó la cuota de {afectados.Count} {(afectados.Count == 1 ? "residente" : "residentes")} de $ {Pesos(actual)} a $ {Pesos(nuevo)} y {cuotasDelMes.Count} {(cuotasDelMes.Count == 1 ? "cuota pendiente" : "cuotas pendientes")} de {Mes(periodo)}. Rige también para las cuotas que se generen desde ahora"
        });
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

        // La cuota mensual es mayor a 0 (la base lo exige); si de todos modos hubiera un residente con 0, no se le genera una cuota de 0.
        var conCuotaCero = conCama.Count(x => x.MonthlyFeeAmount <= 0);
        var nuevas = conCama.Where(x => !yaTienen.Contains(x.Id) && x.MonthlyFeeAmount > 0).ToList();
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

        var yaExistian = conCama.Count(x => yaTienen.Contains(x.Id));
        var mensaje = cuotas.Count == 0
            ? $"No se creó ninguna cuota de {Mes(periodo)}: " + (conCama.Count == 0 ? "no hay residentes con cama" : "ya estaban generadas")
            : $"Se generaron {cuotas.Count} cuotas de {Mes(periodo)}" + (yaExistian > 0 ? $" ({yaExistian} ya existían)" : "")
              + (sinCama > 0 ? $"; {sinCama} residentes sin cama no tienen cuota" : "");
        if (conCuotaCero > 0) mensaje += (cuotas.Count == 0 ? "" : "; ") + $"{conCuotaCero} {(conCuotaCero == 1 ? "residente con cuota 0 no tiene cuota" : "residentes con cuota 0 no tienen cuota")}: cargales su valor";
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
