using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>
/// HU14 habitaciones y camas. Reglas: las camas no se borran, se deshabilitan y conservan su historial (RNF03);
/// una cama ocupada (asignación vigente, end_date nulo) no se quita de su habitación ni se deshabilita
/// (AGENTS.md, decisión de Ramiro 13/12: "Esa cama está ocupada"). Cada cambio escribe una fila en audit_log.
/// </summary>
public partial class HabitacionService(RupiDbContext db)
{
    public const string CamaOcupada = "Esa cama está ocupada";

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public async Task<Resultado> Crear(int actorId, CrearHabitacionRequest p)
    {
        var numero = p.Number!.Trim();
        await using var tx = await db.Database.BeginTransactionAsync();
        // Bloquea la residencia: dos altas simultáneas (doble clic) no crean el mismo número dos veces.
        var unidad = await UnidadActivaBloqueada(p.BusinessUnitId!.Value);
        if (unidad is null) return NoExisteResidencia();
        if (await NumeroRepetido(unidad.Id, numero, null)) return Repetida(numero);

        var h = new Habitacion { BusinessUnitId = unidad.Id, Number = numero, RoomType = p.RoomType!.Trim(), Gender = Limpio(p.Gender) };
        for (var i = 1; i <= p.BedCount!.Value; i++) h.Camas.Add(new Cama { Number = $"C{i}", IsActive = true });
        db.Habitaciones.Add(h);
        await db.SaveChangesAsync();
        await Auditar(actorId, "crear", "rooms", h.Id, unidad.Id, new
        {
            number = h.Number, room_type = h.RoomType, gender = h.Gender, camas = h.Camas.Select(c => c.Number)
        });
        await tx.CommitAsync();
        return new Resultado(201, new { id = h.Id, mensaje = $"Se creó la habitación {h.Number} con {h.Camas.Count} camas" });
    }

    public async Task<Resultado> Modificar(int actorId, int id, ModificarHabitacionRequest p)
    {
        var numero = p.Number!.Trim();
        await using var tx = await db.Database.BeginTransactionAsync();
        var h = await db.Habitaciones.FirstOrDefaultAsync(x => x.Id == id);
        if (h is null) return new Resultado(404, new { mensaje = "La habitación no existe" });
        // Bloquea la residencia (número único) y las camas de la habitación (nadie las asigna mientras se quitan).
        // Orden de bloqueos: residencia y después camas, igual que DeshabilitarCama (si no, deadlock entre los dos).
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM business_units WHERE id = {h.BusinessUnitId} FOR UPDATE");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM beds WHERE room_id = {id} ORDER BY id FOR UPDATE");
        // Se leyó antes de esperar los bloqueos: se recarga para validar y auditar el "antes" vigente.
        await db.Entry(h).ReloadAsync();
        if (await NumeroRepetido(h.BusinessUnitId, numero, id)) return Repetida(numero);

        var camas = await db.Camas.Where(c => c.RoomId == id).OrderBy(c => c.Id).ToListAsync();
        var activas = camas.Where(c => c.IsActive).ToList();
        var antes = new { number = h.Number, room_type = h.RoomType, gender = h.Gender, camas = activas.Count };
        var pedidas = p.BedCount!.Value;
        var deshabilitadas = new List<string>();
        var agregadas = new List<string>();

        if (pedidas < activas.Count)
        {
            // La cama sobrante es la última de la habitación (SSD 15: "La cama 4 se deshabilitó"). Si está ocupada, no se quita.
            var sobrantes = activas.OrderByDescending(c => c.Id).Take(activas.Count - pedidas).ToList();
            var ids = sobrantes.Select(c => c.Id).ToList();
            var ocupadas = await db.AsignacionesDeCama.Where(a => ids.Contains(a.BedId) && a.EndDate == null).Select(a => a.BedId).ToListAsync();
            if (ocupadas.Count > 0)
            {
                var nombres = string.Join(", ", sobrantes.Where(c => ocupadas.Contains(c.Id)).OrderBy(c => c.Id).Select(c => c.Number));
                return new Resultado(409, new { mensaje = $"{CamaOcupada} ({nombres}): no se puede quitar de la habitación {h.Number}" });
            }
            foreach (var c in sobrantes.OrderBy(c => c.Id)) { c.IsActive = false; deshabilitadas.Add(c.Number); }
        }
        else if (pedidas > activas.Count)
        {
            // Camas nuevas con el número siguiente; las deshabilitadas quedan como están, con su historial.
            var siguiente = camas.Select(c => NumeroDeCama(c.Number)).DefaultIfEmpty(0).Max() + 1;
            for (var i = activas.Count; i < pedidas; i++, siguiente++)
            {
                var c = new Cama { RoomId = id, Number = $"C{siguiente}", IsActive = true };
                db.Camas.Add(c);
                agregadas.Add(c.Number);
            }
        }

        h.Number = numero;
        h.RoomType = p.RoomType!.Trim();
        h.Gender = Limpio(p.Gender);
        await db.SaveChangesAsync();
        await Auditar(actorId, "modificar", "rooms", h.Id, h.BusinessUnitId, new
        {
            antes,
            despues = new { number = h.Number, room_type = h.RoomType, gender = h.Gender, camas = pedidas },
            camas_deshabilitadas = deshabilitadas,
            camas_agregadas = agregadas
        });
        await tx.CommitAsync();

        var mensaje = $"Se modificó la habitación {h.Number}";
        if (deshabilitadas.Count == 1) mensaje += $"; se deshabilitó la cama {deshabilitadas[0]} (conserva su historial)";
        if (deshabilitadas.Count > 1) mensaje += $"; se deshabilitaron las camas {string.Join(", ", deshabilitadas)} (conservan su historial)";
        if (agregadas.Count == 1) mensaje += $"; se agregó la cama {agregadas[0]}";
        if (agregadas.Count > 1) mensaje += $"; se agregaron las camas {string.Join(", ", agregadas)}";
        return new Resultado(200, new { id = h.Id, mensaje });
    }

    public async Task<Resultado> DeshabilitarCama(int actorId, int camaId)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var unidadId = await db.Camas.Where(x => x.Id == camaId).Select(x => (int?)x.Habitacion!.BusinessUnitId).FirstOrDefaultAsync();
        if (unidadId is null) return new Resultado(404, new { mensaje = "La cama no existe" });
        // Mismo orden de bloqueos que Modificar: primero la residencia, después la cama. Al auditar, la FK de audit_log
        // pide la residencia; si la cama se bloqueara primero, un Modificar simultáneo de la habitación haría deadlock.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM business_units WHERE id = {unidadId} FOR UPDATE");
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM beds WHERE id = {camaId} FOR UPDATE");
        var c = await db.Camas.Include(x => x.Habitacion).FirstOrDefaultAsync(x => x.Id == camaId);
        if (c is null) return new Resultado(404, new { mensaje = "La cama no existe" });
        if (!c.IsActive) return new Resultado(409, new { mensaje = $"La cama {c.Number} ya está deshabilitada" });
        if (await db.AsignacionesDeCama.AnyAsync(a => a.BedId == camaId && a.EndDate == null))
            return new Resultado(409, new { mensaje = $"{CamaOcupada} ({c.Number}): no se puede deshabilitar" });

        c.IsActive = false;
        await db.SaveChangesAsync();
        await Auditar(actorId, "inactivar", "beds", c.Id, c.Habitacion!.BusinessUnitId, new { room = c.Habitacion.Number, number = c.Number });
        await tx.CommitAsync();
        return new Resultado(200, new { id = c.Id, mensaje = $"Se deshabilitó la cama {c.Number} de la habitación {c.Habitacion.Number} (conserva su historial)" });
    }

    /// <summary>Habitaciones de una residencia (siempre, aunque no tengan camas activas) con sus camas activas, libres u ocupadas según la asignación vigente, y el resumen por género y tipo de habitación.</summary>
    public async Task<Resultado> Disponibilidad(int unidadId)
    {
        var unidad = await db.Unidades.AsNoTracking().FirstOrDefaultAsync(u => u.Id == unidadId && u.IsActive);
        if (unidad is null) return NoExisteResidencia();

        var habitaciones = await db.Habitaciones.AsNoTracking().Where(h => h.BusinessUnitId == unidadId)
            .Select(h => new { h.Id, h.Number, h.RoomType, h.Gender, Camas = h.Camas.Where(c => c.IsActive).OrderBy(c => c.Id).Select(c => new { c.Id, c.Number }).ToList() })
            .OrderBy(h => h.Number).ToListAsync();
        var idsCamas = habitaciones.SelectMany(h => h.Camas.Select(c => c.Id)).ToList();
        var ocupadas = (await db.AsignacionesDeCama.AsNoTracking().Where(a => idsCamas.Contains(a.BedId) && a.EndDate == null)
            .Select(a => a.BedId).ToListAsync()).ToHashSet();

        var vista = habitaciones.Select(h => new
        {
            id = h.Id, numero = h.Number, tipoHabitacion = h.RoomType, genero = h.Gender,
            camas = h.Camas.Select(c => new { id = c.Id, numero = c.Number, estado = ocupadas.Contains(c.Id) ? "ocupada" : "libre" }).ToList()
        }).ToList();
        var resumen = vista.SelectMany(h => h.camas.Select(c => new { h.genero, h.tipoHabitacion, c.estado }))
            .GroupBy(x => new { x.genero, x.tipoHabitacion })
            .OrderBy(g => g.Key.genero).ThenBy(g => g.Key.tipoHabitacion)
            .Select(g => new
            {
                g.Key.genero, g.Key.tipoHabitacion, camas = g.Count(),
                libres = g.Count(x => x.estado == "libre"), ocupadas = g.Count(x => x.estado == "ocupada")
            }).ToList();

        // Estado vacío (HU14b CA3): la residencia no tiene camas activas. Las habitaciones se devuelven igual, aunque no
        // tengan camas activas, para poder editarlas (si no, al deshabilitar todas las camas desaparecían de la pantalla).
        var vacio = idsCamas.Count == 0;
        string? mensaje = !vacio ? null
            : vista.Count == 0 ? $"La residencia {unidad.Name} no tiene camas cargadas"
            : $"La residencia {unidad.Name} no tiene camas habilitadas";
        return new Resultado(200, new
        {
            unidad = new { id = unidad.Id, nombre = unidad.Name },
            vacio,
            mensaje,
            resumen,
            habitaciones = vista
        });
    }

    /// <summary>
    /// Porcentaje de ocupación por residencia en un período (Estimado): camas activas con una asignación que se
    /// superpone con el período, sobre el total de camas activas de la residencia.
    /// </summary>
    public async Task<Resultado> Ocupacion(DateOnly desde, DateOnly hasta)
    {
        var unidades = await db.Unidades.AsNoTracking().Where(u => u.IsActive && u.UnitType == "residencia")
            .OrderBy(u => u.Name).Select(u => new { u.Id, u.Name }).ToListAsync();
        var camas = await db.Camas.AsNoTracking().Where(c => c.IsActive)
            .Select(c => new { c.Id, c.Habitacion!.BusinessUnitId }).ToListAsync();
        var ocupadas = (await db.AsignacionesDeCama.AsNoTracking()
            .Where(a => a.StartDate <= hasta && (a.EndDate == null || a.EndDate >= desde))
            .Select(a => a.BedId).Distinct().ToListAsync()).ToHashSet();

        var residencias = unidades.Select(u =>
        {
            var deLaUnidad = camas.Where(c => c.BusinessUnitId == u.Id).ToList();
            var total = deLaUnidad.Count;
            var enUso = deLaUnidad.Count(c => ocupadas.Contains(c.Id));
            var porcentaje = total == 0 ? 0m : Math.Round(enUso * 100m / total, 2);
            return new { id = u.Id, nombre = u.Name, camas = total, ocupadas = enUso, porcentaje };
        }).ToList();
        return new Resultado(200, new { desde, hasta, residencias });
    }

    private async Task<UnidadDeNegocio?> UnidadActivaBloqueada(int unidadId)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT id FROM business_units WHERE id = {unidadId} FOR UPDATE");
        return await db.Unidades.FirstOrDefaultAsync(u => u.Id == unidadId && u.IsActive);
    }

    // Número de habitación único dentro de la residencia, sin distinguir mayúsculas (H1 = h1). Deducido del criterio de users.
    private Task<bool> NumeroRepetido(int unidadId, string numero, int? excepto)
    {
        var buscado = numero.ToLower();
        return db.Habitaciones.AnyAsync(h => h.BusinessUnitId == unidadId && h.Number.ToLower() == buscado && h.Id != excepto);
    }

    private static Resultado NoExisteResidencia() => new(404, new { mensaje = "La residencia no existe o está inactiva" });
    private static Resultado Repetida(string numero) => new(409, new { mensaje = $"Ya existe la habitación {numero} en esa residencia" });
    private static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static int NumeroDeCama(string numero)
    {
        var m = DigitosFinales().Match(numero);
        return m.Success && int.TryParse(m.Value, out var n) ? n : 0;
    }

    [GeneratedRegex(@"\d+$")]
    private static partial Regex DigitosFinales();

    private async Task Auditar(int userId, string accion, string tabla, int registro, int unidadId, object detalle)
    {
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = userId, ActionAt = Ahora(), Action = accion, TableName = tabla, RecordId = registro,
            BusinessUnitId = unidadId, Detail = JsonSerializer.Serialize(detalle)
        });
        await db.SaveChangesAsync();
    }
}
