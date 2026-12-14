using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Rupi.Api.Datos;

namespace Rupi.Api.Servicios;

public record Resultado(int Estado, object Cuerpo);

public class UsuarioService(RupiDbContext db, IPasswordHasher<Usuario> hasher)
{
    private static readonly string HashFicticio =
        new PasswordHasher<Usuario>(Rupi.Api.Seguridad.ParametrosHash.Opciones()).HashPassword(new Usuario(), "contraseña-ficticia-que-nadie-usa");

    private static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

    public async Task<Usuario?> Autenticar(string? userName, string? password)
    {
        if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password)) return null;
        // Sin distinguir mayúsculas ni espacios de los bordes, igual que el alta (índice ux_users_user_name_lower).
        var buscado = userName.Trim().ToLower();
        var u = await db.Usuarios.FirstOrDefaultAsync(x => x.UserName.ToLower() == buscado && x.IsActive);
        if (u is null)
        {
            // Usuario inexistente: se hace igual el trabajo de verificar un hash, para que el tiempo de respuesta
            // no revele si el usuario existe (OWASP ASVS 2.2.x, enumeración de usuarios).
            hasher.VerifyHashedPassword(new Usuario(), HashFicticio, password);
            return null;
        }
        var r = hasher.VerifyHashedPassword(u, u.PasswordHash, password);
        if (r == PasswordVerificationResult.Failed) return null;
        if (r == PasswordVerificationResult.SuccessRehashNeeded)
        {
            // Hash guardado con menos iteraciones: se actualiza ahora que se conoce la contraseña.
            u.PasswordHash = hasher.HashPassword(u, password);
            await db.SaveChangesAsync();
        }
        return u;
    }

    public Task<List<PermisoModulo>> Modulos(int userId) =>
        db.Permisos.AsNoTracking().Where(p => p.UserId == userId && (p.CanView || p.CanModify)).OrderBy(p => p.ModuleCode).ToListAsync();

    public async Task<Resultado> Crear(int actorId, string userName, string password, bool esAdmin = false)
    {
        userName = userName.Trim();
        // Único sin distinguir mayúsculas: ADMIN_TEST y admin_test son el mismo usuario (decisión deducida 13/12).
        // El índice único ux_users_user_name_lower de la base es la garantía final; esta consulta evita el error en el caso común.
        var ya = userName.ToLower();
        if (await db.Usuarios.AnyAsync(u => u.UserName.ToLower() == ya))
            return Repetido(userName);

        var u = new Usuario { UserName = userName, IsAdmin = esAdmin, IsActive = true };
        u.PasswordHash = hasher.HashPassword(u, password);
        // El alta y su fila de auditoría van en una sola transacción: si falla una, no queda la otra.
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            db.Usuarios.Add(u);
            await db.SaveChangesAsync();
            await Auditar(actorId == 0 ? u.Id : actorId, "crear", "users", u.Id, new { user_name = u.UserName });
            await tx.CommitAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Doble clic o pedidos simultáneos: la base rechazó el duplicado; se responde 409 y no queda nada a medias.
            return Repetido(userName);
        }
        return new Resultado(201, new { id = u.Id, mensaje = $"Se creó el usuario {u.UserName} (sin permisos)" });
    }

    private static Resultado Repetido(string userName) => new(409, new { mensaje = $"El usuario {userName} ya existe" });

    public async Task<Resultado> AsignarPermisos(int actorId, int userId, IEnumerable<PermisoRequest> pedidos)
    {
        var u = await db.Usuarios.FindAsync(userId);
        if (u is null) return new Resultado(404, new { mensaje = "El usuario no existe" });

        await using var tx = await db.Database.BeginTransactionAsync();
        // Un solo comando atómico por módulo (INSERT ... ON CONFLICT) y en orden fijo: dos "Guardar" simultáneos
        // no chocan (sin 500) y queda una fila por usuario y módulo. Modificar implica ver.
        foreach (var p in pedidos.OrderBy(x => x.ModuleCode, StringComparer.Ordinal))
        {
            var ver = p.CanView || p.CanModify;
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO user_module_permissions (user_id, module_code, can_view, can_modify)
                VALUES ({userId}, {p.ModuleCode}, {ver}, {p.CanModify})
                ON CONFLICT (user_id, module_code) DO UPDATE SET can_view = EXCLUDED.can_view, can_modify = EXCLUDED.can_modify");
        }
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
