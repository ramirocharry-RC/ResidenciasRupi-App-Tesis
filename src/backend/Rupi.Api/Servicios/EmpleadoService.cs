using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>Ficha de empleados (HU16): alta, consulta, modificación e inactivación. Cada cambio escribe audit_log
/// en la misma transacción. Nunca se borra una ficha (se inactiva).</summary>
public class EmpleadoService(RupiDbContext db)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public Task<List<Empleado>> Listar() =>
        db.Empleados.AsNoTracking().OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ThenBy(e => e.Id).ToListAsync();

    public Task<Empleado?> Buscar(int id) => db.Empleados.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);

    public async Task<Resultado> Crear(int actorId, EmpleadoRequest p)
    {
        var e = new Empleado { IsActive = true };
        Copiar(p, e);
        await using var tx = await db.Database.BeginTransactionAsync();
        if (await DocumentoRepetido(e.DocumentNumber, null)) return Repetido();
        db.Empleados.Add(e);
        await db.SaveChangesAsync();
        await Auditar(actorId, "crear", e.Id, Detalle(e));
        await tx.CommitAsync();
        return new Resultado(201, new { id = e.Id, mensaje = $"Se guardó la ficha de {Nombre(e)}" });
    }

    public async Task<Resultado> Modificar(int actorId, int id, EmpleadoRequest p)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var e = await db.Empleados.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return NoExiste();
        Copiar(p, e);
        if (await DocumentoRepetido(e.DocumentNumber, id)) return Repetido();
        await db.SaveChangesAsync();
        await Auditar(actorId, "modificar", e.Id, Detalle(e));
        await tx.CommitAsync();
        return new Resultado(200, new { id = e.Id, mensaje = $"Se modificó la ficha de {Nombre(e)}" });
    }

    public async Task<Resultado> Inactivar(int actorId, int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var e = await db.Empleados.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return NoExiste();
        // Ya inactiva: no cambia ningún dato, así que no se escribe audit_log (Estimado, ver docs/historias/HU16).
        if (!e.IsActive) return new Resultado(200, new { id = e.Id, mensaje = $"La ficha de {Nombre(e)} ya estaba inactiva" });
        e.IsActive = false;
        await db.SaveChangesAsync();
        await Auditar(actorId, "inactivar", e.Id, new { nombre = Nombre(e) });
        await tx.CommitAsync();
        return new Resultado(200, new { id = e.Id, mensaje = $"Se inactivó la ficha de {Nombre(e)}" });
    }

    private static void Copiar(EmpleadoRequest p, Empleado e)
    {
        e.FirstName = p.FirstName!.Trim();
        e.LastName = p.LastName!.Trim();
        e.DocumentNumber = Opcional(p.DocumentNumber);
        e.Phone = Opcional(p.Phone);
        e.Position = Opcional(p.Position);
    }

    private static string? Opcional(string? t) => string.IsNullOrWhiteSpace(t) ? null : t.Trim();

    /// <summary>Documento único si se carga (spec HU16, sección 7, Estimado). La tabla no tiene índice único, así que
    /// se toma un candado de la transacción por documento: dos guardados simultáneos con el mismo documento se ordenan
    /// y el segundo ve al primero (sin cambiar el esquema).</summary>
    private async Task<bool> DocumentoRepetido(string? documento, int? excepto)
    {
        if (documento is null) return false;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"employees.document_number:" + documento}))");
        return await db.Empleados.AnyAsync(x => x.DocumentNumber == documento && x.Id != excepto);
    }

    private static string Nombre(Empleado e) => $"{e.FirstName} {e.LastName}";

    private static object Detalle(Empleado e) => new
    {
        first_name = e.FirstName, last_name = e.LastName, document_number = e.DocumentNumber, phone = e.Phone, position = e.Position
    };

    private static Resultado Repetido() => new(409, new { mensaje = "El empleado ya existe" });
    private static Resultado NoExiste() => new(404, new { mensaje = "El empleado no existe" });

    private async Task Auditar(int userId, string accion, int registro, object detalle)
    {
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = userId, ActionAt = Ahora(), Action = accion, TableName = "employees", RecordId = registro,
            Detail = JsonSerializer.Serialize(detalle)
        });
        await db.SaveChangesAsync();
    }
}
