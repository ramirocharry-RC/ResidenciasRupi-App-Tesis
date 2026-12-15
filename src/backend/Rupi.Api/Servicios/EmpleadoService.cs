using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

/// <summary>Ficha de empleados (HU16): alta, consulta, modificación e inactivación. Cada cambio escribe audit_log
/// en la misma transacción. Nunca se borra una ficha (se inactiva).</summary>
public class EmpleadoService(RupiDbContext db)
{
    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    /// <summary>Lista paginada (20 por defecto, tope 100), ordenada por apellido, nombre e id.
    /// Con <paramref name="buscar"/>, filtra en el servidor por nombre, apellido, "nombre apellido", "apellido nombre" o documento (sin distinguir mayúsculas).</summary>
    public Task<ListaPaginada<Empleado>> Listar(int pagina, int tamano, string? buscar = null)
    {
        IQueryable<Empleado> q = db.Empleados.AsNoTracking();
        var patron = Paginacion.Patron(buscar);
        if (patron is not null)
            q = q.Where(e => EF.Functions.ILike(EF.Functions.Unaccent(e.FirstName), EF.Functions.Unaccent(patron), "\\") || EF.Functions.ILike(EF.Functions.Unaccent(e.LastName), EF.Functions.Unaccent(patron), "\\")
                || EF.Functions.ILike(EF.Functions.Unaccent(e.FirstName + " " + e.LastName), EF.Functions.Unaccent(patron), "\\") || EF.Functions.ILike(EF.Functions.Unaccent(e.LastName + " " + e.FirstName), EF.Functions.Unaccent(patron), "\\")
                || (e.DocumentNumber != null && EF.Functions.ILike(EF.Functions.Unaccent(e.DocumentNumber), EF.Functions.Unaccent(patron), "\\")));
        return Paginacion.Paginar(q.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ThenBy(e => e.Id), e => e, pagina, tamano);
    }

    public Task<Empleado?> Buscar(int id) => db.Empleados.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);

    public async Task<Resultado> Crear(int actorId, EmpleadoRequest p)
    {
        var e = new Empleado { IsActive = true };
        Copiar(p, e);
        await using var tx = await db.Database.BeginTransactionAsync();
        if (await EsRepetido(e, null)) return Repetido();
        db.Empleados.Add(e);
        await db.SaveChangesAsync();
        await Auditar(actorId, "crear", e.Id, Campos(e));
        await tx.CommitAsync();
        return new Resultado(201, new { id = e.Id, mensaje = $"Se guardó la ficha de {Nombre(e)}" });
    }

    public async Task<Resultado> Modificar(int actorId, int id, EmpleadoRequest p)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var e = await db.Empleados.FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return NoExiste();
        var antes = Campos(e); // estado anterior, antes de copiar los cambios
        Copiar(p, e);
        if (await EsRepetido(e, id)) return Repetido();
        var despues = Campos(e);
        var cambiados = antes.Keys.Where(k => !Equals(antes[k], despues[k])).ToList();
        // Sin cambios: no se escribe audit_log (como Inactivar sobre una ficha ya inactiva; revisión QA del PR #32).
        if (cambiados.Count == 0) return new Resultado(200, new { id = e.Id, mensaje = $"La ficha de {Nombre(e)} no tuvo cambios" });
        await db.SaveChangesAsync();
        // Convención {"antes": ..., "despues": ...} con los campos que cambiaron (como HU12 e HU17), la que lee HU19.
        await Auditar(actorId, "modificar", e.Id, new
        {
            antes = cambiados.ToDictionary(k => k, k => antes[k]),
            despues = cambiados.ToDictionary(k => k, k => despues[k])
        });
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
        await Auditar(actorId, "inactivar", e.Id, new { antes = new { is_active = true }, despues = new { is_active = false } });
        await tx.CommitAsync();
        return new Resultado(200, new { id = e.Id, mensaje = $"Se inactivó la ficha de {Nombre(e)}" });
    }

    private static void Copiar(EmpleadoRequest p, Empleado e)
    {
        e.FirstName = p.FirstName!.Trim();
        e.LastName = p.LastName!.Trim();
        e.DocumentNumber = Documento.Normalizar(p.DocumentNumber); // solo dígitos: 4.192.420 y 4192420 son el mismo DNI
        e.Phone = Opcional(p.Phone);
        e.Position = Opcional(p.Position);
    }

    private static string? Opcional(string? t) => string.IsNullOrWhiteSpace(t) ? null : t.Trim();

    /// <summary>Repetido = mismo DNI (documento único si se carga; decisión de Ramiro 15/12). Los nombres repetidos se permiten: dos
    /// personas pueden llamarse igual. La tabla no tiene índice único, así que se toma un candado de la transacción por documento:
    /// dos guardados simultáneos con el mismo documento se ordenan y el segundo ve al primero (sin cambiar el esquema).</summary>
    private async Task<bool> EsRepetido(Empleado e, int? excepto)
    {
        if (e.DocumentNumber is null) return false;
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"employees.document_number:" + e.DocumentNumber}))");
        return await db.Empleados.AnyAsync(x => x.DocumentNumber == e.DocumentNumber && x.Id != excepto);
    }

    private static string Nombre(Empleado e) => $"{e.FirstName} {e.LastName}";

    /// <summary>Campos editables de la ficha con el nombre de su columna (detalle de audit_log).</summary>
    private static Dictionary<string, string?> Campos(Empleado e) => new()
    {
        ["first_name"] = e.FirstName, ["last_name"] = e.LastName, ["document_number"] = e.DocumentNumber, ["phone"] = e.Phone,
        ["position"] = e.Position
    };

    private static Resultado Repetido() => new(409, new { mensaje = "Ya existe un empleado con ese DNI" });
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
