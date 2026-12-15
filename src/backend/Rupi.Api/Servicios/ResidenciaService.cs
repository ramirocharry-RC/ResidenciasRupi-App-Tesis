using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

public record UnidadDto(int Id, string Name, string UnitType, bool IsActive);

/// <summary>HU12a y HU12b: alta e inactivación de residencias y kioscos (business_units). Nunca se borran.</summary>
public class ResidenciaService(RupiDbContext db)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    /// <summary>"la residencia X" / "el kiosco X", para los carteles.</summary>
    private static string Rotulo(UnidadDeNegocio u) => (u.UnitType == "kiosco" ? "el kiosco " : "la residencia ") + u.Name;

    private static UnidadDto Dto(UnidadDeNegocio u) => new(u.Id, u.Name, u.UnitType, u.IsActive);

    /// <summary>Selectores: solo las activas, paginadas (20 por defecto, tope 100). Con incluirInactivas, también las inactivas (consultas históricas).</summary>
    public Task<ListaPaginada<UnidadDto>> Listar(bool incluirInactivas, int pagina, int tamano, string? buscar = null)
    {
        var q = db.Unidades.AsNoTracking().Where(u => incluirInactivas || u.IsActive);
        var patron = Paginacion.Patron(buscar);
        if (patron is not null) q = q.Where(u => EF.Functions.ILike(EF.Functions.Unaccent(u.Name), EF.Functions.Unaccent(patron), "\\"));
        return Paginacion.Paginar(q.OrderBy(u => u.Name).ThenBy(u => u.Id), u => new UnidadDto(u.Id, u.Name, u.UnitType, u.IsActive), pagina, tamano);
    }

    public async Task<Resultado> Obtener(int id)
    {
        var u = await db.Unidades.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        return u is null ? NoExiste() : new Resultado(200, Dto(u));
    }

    public async Task<Resultado> Crear(int actorId, string nombre, string tipo)
    {
        nombre = nombre.Trim();
        await using var tx = await db.Database.BeginTransactionAsync();
        // La base no tiene índice único por nombre (schema.sql): se serializan las altas con un bloqueo de la transacción,
        // así dos "Guardar" simultáneos no dejan dos unidades con el mismo nombre.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext('business_units.name'))");
        // Repetido sin distinguir mayúsculas ni espacios de los bordes, también contra las inactivas (Deducido, como users).
        var buscado = nombre.ToLower();
        if (await db.Unidades.AnyAsync(u => u.Name.Trim().ToLower() == buscado))
            return new Resultado(409, new { mensaje = $"La residencia o kiosco {nombre} ya existe" });

        var u = new UnidadDeNegocio { Name = nombre, UnitType = tipo, IsActive = true };
        db.Unidades.Add(u);
        await db.SaveChangesAsync();
        await Auditar(actorId, "crear", u.Id, new { name = u.Name, unit_type = u.UnitType, is_active = true });
        await tx.CommitAsync();
        return new Resultado(201, new { id = u.Id, mensaje = $"Se creó {Rotulo(u)}" });
    }

    public async Task<Resultado> Inactivar(int actorId, int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        // FOR UPDATE: dos inactivaciones simultáneas no escriben dos filas de auditoría.
        var u = await db.Unidades.FromSqlInterpolated($"SELECT * FROM business_units WHERE id = {id} FOR UPDATE").FirstOrDefaultAsync();
        if (u is null) return NoExiste();
        if (!u.IsActive) return new Resultado(409, new { mensaje = $"{Mayuscula(Rotulo(u))} ya está {(u.UnitType == "kiosco" ? "inactivo" : "inactiva")}" });

        // Residente activo de la unidad: activo y con asignación de cama vigente (end_date nulo) en una habitación de la unidad.
        var activos = await db.Database.SqlQuery<int>($@"
            SELECT count(DISTINCT r.id)::int AS ""Value""
            FROM residents r
            JOIN bed_assignments a ON a.resident_id = r.id AND a.end_date IS NULL
            JOIN beds b ON b.id = a.bed_id
            JOIN rooms h ON h.id = b.room_id
            WHERE h.business_unit_id = {id} AND r.is_active").SingleAsync();
        if (activos > 0)
            return new Resultado(409, new
            {
                mensaje = $"{Mayuscula(Rotulo(u))} tiene {activos} {(activos == 1 ? "residente activo" : "residentes activos")}: no se puede inactivar",
                residentesActivos = activos
            });

        u.IsActive = false;
        await db.SaveChangesAsync();
        await Auditar(actorId, "inactivar", u.Id, new { antes = new { is_active = true }, despues = new { is_active = false } });
        await tx.CommitAsync();
        return new Resultado(200, new { mensaje = $"Se inactivó {Rotulo(u)}" });
    }

    private static string Mayuscula(string s) => char.ToUpper(s[0]) + s[1..];

    private static Resultado NoExiste() => new(404, new { mensaje = "La residencia o kiosco no existe" });

    private async Task Auditar(int userId, string accion, int unidadId, object detalle)
    {
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = userId, ActionAt = Ahora(), Action = accion, TableName = "business_units", RecordId = unidadId,
            BusinessUnitId = unidadId, Detail = JsonSerializer.Serialize(detalle)
        });
        await db.SaveChangesAsync();
    }
}
