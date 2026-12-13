using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>
/// HU06b Alta de residente con cama. Reglas: queda activo con una asignación vigente (end_date nulo) desde la fecha de
/// ingreso; una cama ocupada no se asigna a otro residente ("Esa cama está ocupada", decisión de Ramiro 13/12); la cama
/// debe estar activa y su residencia también (HU14, decisión de concurrencia). El residente nunca se borra (RNF03).
/// El alta, la asignación y su fila de audit_log van en una sola transacción.
/// </summary>
public class ResidenteService(RupiDbContext db)
{
    public const string CamaOcupada = HabitacionService.CamaOcupada;

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public async Task<Resultado> DarDeAlta(int actorId, AltaResidenteRequest p)
    {
        var camaId = p.BedId!.Value;
        await using var tx = await db.Database.BeginTransactionAsync();

        // La residencia de una cama no cambia (rooms.business_unit_id no se modifica), así que se lee sin bloquear
        // para tomar los bloqueos en el mismo orden que HabitacionService.Modificar (residencia y después cama) y no trabarse.
        var unidadId = await db.Camas.AsNoTracking().Where(c => c.Id == camaId)
            .Select(c => (int?)c.Habitacion!.BusinessUnitId).FirstOrDefaultAsync();
        if (unidadId is null) return new Resultado(404, new { mensaje = "La cama no existe" });

        // FOR SHARE en la residencia: no se inactiva (HU12b) mientras se asigna una de sus camas.
        // FOR UPDATE en la cama: nadie la asigna ni la deshabilita (HU14) hasta que termine esta alta.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM business_units WHERE id = {unidadId} FOR SHARE");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM beds WHERE id = {camaId} FOR UPDATE");

        var cama = await db.Camas.Include(c => c.Habitacion).FirstAsync(c => c.Id == camaId);
        var habitacion = cama.Habitacion!;
        var unidad = await db.Unidades.AsNoTracking().FirstAsync(u => u.Id == habitacion.BusinessUnitId);
        if (!unidad.IsActive)
            return new Resultado(409, new { mensaje = $"La residencia {unidad.Name} está inactiva: elegí una cama de una residencia activa" });
        if (!cama.IsActive)
            return new Resultado(409, new { mensaje = $"La cama {cama.Number} de la habitación {habitacion.Number} está deshabilitada: elegí otra" });
        if (await db.AsignacionesDeCama.AnyAsync(a => a.BedId == camaId && a.EndDate == null))
            return Ocupada(cama, habitacion);

        var r = new Residente
        {
            FirstName = p.FirstName!.Trim(), LastName = p.LastName!.Trim(), DocumentNumber = Limpio(p.DocumentNumber),
            Phone = Limpio(p.Phone), Email = Limpio(p.Email), MonthlyFeeAmount = p.MonthlyFeeAmount!.Value, IsActive = true
        };
        db.Residentes.Add(r);
        await db.SaveChangesAsync();
        var asignacion = new AsignacionDeCama { ResidentId = r.Id, BedId = camaId, StartDate = p.StartDate!.Value };
        db.AsignacionesDeCama.Add(asignacion);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Garantía final de la base (ux_bed_current_assignment): la transacción se deshace y no queda el residente.
            return Ocupada(cama, habitacion);
        }

        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "residents", RecordId = r.Id,
            BusinessUnitId = unidad.Id,
            Detail = JsonSerializer.Serialize(new
            {
                first_name = r.FirstName, last_name = r.LastName, document_number = r.DocumentNumber, phone = r.Phone,
                email = r.Email, monthly_fee_amount = r.MonthlyFeeAmount, is_active = r.IsActive,
                asignacion = new { id = asignacion.Id, bed_id = camaId, cama = cama.Number, habitacion = habitacion.Number, start_date = asignacion.StartDate }
            })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(201, new
        {
            id = r.Id,
            mensaje = $"Se dio de alta a {r.FirstName} {r.LastName} en la cama {cama.Number} de la habitación {habitacion.Number} ({unidad.Name})"
        });
    }

    /// <summary>Camas para el alta (HU06b CA5): activas, de una residencia activa y sin asignación vigente. Las ocupadas no aparecen.</summary>
    public async Task<Resultado> CamasParaAsignar(int unidadId)
    {
        var unidad = await db.Unidades.AsNoTracking().FirstOrDefaultAsync(u => u.Id == unidadId && u.IsActive);
        if (unidad is null) return new Resultado(404, new { mensaje = "La residencia no existe o está inactiva" });

        var camas = await db.Camas.AsNoTracking()
            .Where(c => c.IsActive && c.Habitacion!.BusinessUnitId == unidadId
                && !db.AsignacionesDeCama.Any(a => a.BedId == c.Id && a.EndDate == null))
            .OrderBy(c => c.Habitacion!.Number).ThenBy(c => c.Id)
            .Select(c => new
            {
                id = c.Id, numero = c.Number, habitacionId = c.RoomId, habitacion = c.Habitacion!.Number,
                tipoHabitacion = c.Habitacion.RoomType, genero = c.Habitacion.Gender
            }).ToListAsync();
        var vacio = camas.Count == 0;
        return new Resultado(200, new
        {
            unidad = new { id = unidad.Id, nombre = unidad.Name },
            vacio,
            mensaje = vacio ? $"La residencia {unidad.Name} no tiene camas libres" : null,
            camas
        });
    }

    private static Resultado Ocupada(Cama c, Habitacion h) =>
        new(409, new { mensaje = $"{CamaOcupada} ({c.Number} de la habitación {h.Number}): elegí otra" });

    private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
