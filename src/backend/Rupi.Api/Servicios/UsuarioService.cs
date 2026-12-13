using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

public record Resultado(int Estado, object Cuerpo);

public class UsuarioService(RupiDbContext db, IPasswordHasher<Usuario> hasher)
{
    private static readonly string HashFicticio =
        new PasswordHasher<Usuario>().HashPassword(new Usuario(), "contraseña-ficticia-que-nadie-usa");

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public async Task<Usuario?> Autenticar(string? userName, string? password)
    {
        if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password)) return null;
        var u = await db.Usuarios.FirstOrDefaultAsync(x => x.UserName == userName && x.IsActive);
        if (u is null)
        {
            // Usuario inexistente: se hace igual el trabajo de verificar un hash, para que el tiempo de respuesta
            // no revele si el usuario existe (OWASP ASVS 2.2.x, enumeración de usuarios).
            hasher.VerifyHashedPassword(new Usuario(), HashFicticio, password);
            return null;
        }
        return hasher.VerifyHashedPassword(u, u.PasswordHash, password) == PasswordVerificationResult.Failed ? null : u;
    }

    public Task<List<PermisoModulo>> Modulos(int userId) =>
        db.Permisos.AsNoTracking().Where(p => p.UserId == userId && (p.CanView || p.CanModify)).OrderBy(p => p.ModuleCode).ToListAsync();

    public async Task<Resultado> Crear(int actorId, string userName, string password, bool esAdmin = false)
    {
        userName = userName.Trim();
        if (await db.Usuarios.AnyAsync(u => u.UserName == userName))
            return new Resultado(409, new { mensaje = $"El usuario {userName} ya existe" });

        var u = new Usuario { UserName = userName, IsAdmin = esAdmin, IsActive = true };
        u.PasswordHash = hasher.HashPassword(u, password);
        // El alta y su fila de auditoría van en una sola transacción: si falla una, no queda la otra.
        await using var tx = await db.Database.BeginTransactionAsync();
        db.Usuarios.Add(u);
        await db.SaveChangesAsync();
        await Auditar(actorId == 0 ? u.Id : actorId, "crear", "users", u.Id, new { user_name = u.UserName });
        await tx.CommitAsync();
        return new Resultado(201, new { id = u.Id, mensaje = $"Se creó el usuario {u.UserName} (sin permisos)" });
    }

    public async Task<Resultado> AsignarPermisos(int actorId, int userId, IEnumerable<PermisoRequest> pedidos)
    {
        var u = await db.Usuarios.FindAsync(userId);
        if (u is null) return new Resultado(404, new { mensaje = "El usuario no existe" });

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var p in pedidos)
        {
            var ver = p.CanView || p.CanModify; // modificar implica ver
            var actual = await db.Permisos.FirstOrDefaultAsync(x => x.UserId == userId && x.ModuleCode == p.ModuleCode);
            if (actual is null)
                db.Permisos.Add(new PermisoModulo { UserId = userId, ModuleCode = p.ModuleCode!, CanView = ver, CanModify = p.CanModify });
            else { actual.CanView = ver; actual.CanModify = p.CanModify; }
        }
        await db.SaveChangesAsync();
        await Auditar(actorId, "modificar", "user_module_permissions", userId,
            pedidos.Select(p => new { modulo = p.ModuleCode, ver = p.CanView || p.CanModify, modificar = p.CanModify }));
        await tx.CommitAsync();
        return new Resultado(200, new { mensaje = $"Se actualizaron los permisos de {u.UserName}" });
    }

    private async Task Auditar(int userId, string accion, string tabla, int registro, object detalle)
    {
        db.Auditoria.Add(new RegistroAuditoria
        {
            UserId = userId, ActionAt = Ahora(), Action = accion, TableName = tabla, RecordId = registro,
            Detail = JsonSerializer.Serialize(detalle)
        });
        await db.SaveChangesAsync();
    }
}
