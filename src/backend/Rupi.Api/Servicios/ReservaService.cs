using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>
/// HU06a reservas de camas (CU08, CU09). Reglas: se reserva una cama activa de una residencia activa, sin asignación
/// vigente (est-06: Libre → Reservada) y sin otra reserva para el mismo año (SSD 10); el residente debe estar activo
/// (est-05: Inactivo no vuelve). Las reservas no se borran. Cada alta escribe una fila en audit_log.
/// </summary>
public class ReservaService(RupiDbContext db)
{
    public const string SenaSinLugar =
        "Todavía no se puede registrar la seña: falta decidir dónde se guarda. Registrá la reserva sin seña y anotá la seña aparte";

    /// <summary>Fecha de hoy en Córdoba (Argentina: UTC-3, sin horario de verano).</summary>
    public static DateOnly Hoy() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public async Task<Resultado> Registrar(int actorId, CrearReservaRequest p)
    {
        // Pregunta abierta (HU06a1 CA3): bed_reservations no tiene columna para la seña y registrarla en la cuenta
        // corriente es de HU07c3. Hasta que se decida, no se acepta una seña para no perder el dato en silencio.
        if (p.Sena is not null) return new Resultado(422, new { mensaje = SenaSinLugar });

        var anio = (short)p.ReservationYear!.Value;
        var camaId = p.BedId!.Value;
        await using var tx = await db.Database.BeginTransactionAsync();
        // La residencia de una cama no cambia (rooms.business_unit_id no se modifica), así que se lee sin bloquear para
        // tomar los bloqueos en el mismo orden que HU06b y HabitacionService.Modificar (residencia y después cama).
        var unidadDeLaCama = await db.Camas.AsNoTracking().Where(c => c.Id == camaId)
            .Select(c => (int?)c.Habitacion!.BusinessUnitId).FirstOrDefaultAsync();
        if (unidadDeLaCama is null) return new Resultado(404, new { mensaje = "La cama no existe o está deshabilitada" });

        // FOR SHARE en la residencia: no se inactiva (HU12b) ni se modifica (HU14) mientras se reserva una de sus camas.
        // FOR UPDATE en la cama: dos reservas simultáneas, o una reserva mientras se deshabilita o se asigna la cama,
        // no pasan las dos. Las lecturas siguientes ven lo confirmado por la otra transacción.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM business_units WHERE id = {unidadDeLaCama} FOR SHARE");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM beds WHERE id = {camaId} FOR UPDATE");

        var residente = await db.Residentes.AsNoTracking().FirstOrDefaultAsync(r => r.Id == p.ResidentId && r.IsActive);
        if (residente is null) return new Resultado(404, new { mensaje = "El residente no existe o está inactivo" });

        var cama = await db.Camas.AsNoTracking().Include(c => c.Habitacion)
            .FirstOrDefaultAsync(c => c.Id == camaId && c.IsActive);
        var unidadId = cama?.Habitacion!.BusinessUnitId;
        if (cama is null || !await db.Unidades.AnyAsync(u => u.Id == unidadId && u.IsActive))
            return new Resultado(404, new { mensaje = "La cama no existe o está deshabilitada" });

        var nombreCama = $"{cama.Habitacion!.Number}-{cama.Number}";
        if (await db.AsignacionesDeCama.AnyAsync(a => a.BedId == camaId && a.EndDate == null))
            return new Resultado(409, new { mensaje = $"{HabitacionService.CamaOcupada} ({nombreCama}): no se puede reservar" });
        if (await db.Reservas.AnyAsync(r => r.BedId == camaId && r.ReservationYear == anio))
            return new Resultado(409, new { mensaje = $"Esa cama ya está reservada para {anio} ({nombreCama})" });

        var reserva = new ReservaDeCama { ResidentId = residente.Id, BedId = camaId, ReservationYear = anio, ReservationDate = Hoy() };
        db.Reservas.Add(reserva);
        await db.SaveChangesAsync();
        var nombre = $"{residente.FirstName} {residente.LastName}";
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = actorId, ActionAt = Ahora(), Action = "crear", TableName = "bed_reservations", RecordId = reserva.Id,
            BusinessUnitId = unidadId,
            Detail = JsonSerializer.Serialize(new
            {
                resident_id = residente.Id, residente = nombre, bed_id = camaId, cama = nombreCama,
                reservation_year = anio, reservation_date = reserva.ReservationDate
            })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new Resultado(201, new { id = reserva.Id, mensaje = $"Se reservó la cama {nombreCama} para {nombre} ({anio})" });
    }

    /// <summary>Reservas filtradas por residencia y año (ambos opcionales), con estado vacío y mensaje.</summary>
    public async Task<Resultado> Listar(int? unidadId, int? anio)
    {
        string? nombreUnidad = null;
        if (unidadId is not null)
        {
            nombreUnidad = await db.Unidades.AsNoTracking().Where(u => u.Id == unidadId).Select(u => u.Name).FirstOrDefaultAsync();
            if (nombreUnidad is null) return new Resultado(404, new { mensaje = "La residencia no existe" });
        }

        var consulta =
            from r in db.Reservas.AsNoTracking()
            join c in db.Camas on r.BedId equals c.Id
            join h in db.Habitaciones on c.RoomId equals h.Id
            join u in db.Unidades on h.BusinessUnitId equals u.Id
            join res in db.Residentes on r.ResidentId equals res.Id
            where (unidadId == null || u.Id == unidadId) && (anio == null || r.ReservationYear == anio)
            orderby r.ReservationYear, u.Name, h.Number, c.Id
            select new
            {
                id = r.Id, residenteId = res.Id, residente = res.FirstName + " " + res.LastName,
                residenciaId = u.Id, residencia = u.Name, habitacion = h.Number, camaId = c.Id, cama = c.Number,
                anio = (int)r.ReservationYear, fecha = r.ReservationDate
            };
        var reservas = await consulta.ToListAsync();

        var vacio = reservas.Count == 0;
        var mensaje = vacio
            ? "No hay reservas" + (nombreUnidad is null ? "" : $" en {nombreUnidad}") + (anio is null ? "" : $" para {anio}")
            : null;
        return new Resultado(200, new { vacio, mensaje, reservas });
    }
}
