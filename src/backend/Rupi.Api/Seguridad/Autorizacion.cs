using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;

namespace Rupi.Api.Seguridad;

public enum Permiso { Ver, Modificar }

public static class UsuarioActual
{
    public static int? Id(this ClaimsPrincipal u) =>
        int.TryParse(u.FindFirstValue("sub"), out var id) ? id : null;
}

/// <summary>
/// Control de acceso por módulo en el backend (RNF02). Consulta la base en cada llamada,
/// así un cambio de permisos rige de inmediato y no depende de lo que diga el token.
/// El Administrador tiene acceso total.
/// </summary>
public abstract class FiltroDeAcceso : Attribute, IAsyncAuthorizationFilter
{
    protected abstract bool Permite(Usuario usuario, List<PermisoModulo> permisos);

    public async Task OnAuthorizationAsync(AuthorizationFilterContext ctx)
    {
        var id = ctx.HttpContext.User.Id();
        if (id is null) { ctx.Result = new UnauthorizedObjectResult(new { mensaje = "Iniciá sesión para continuar" }); return; }

        var db = ctx.HttpContext.RequestServices.GetRequiredService<RupiDbContext>();
        var usuario = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id && u.IsActive);
        if (usuario is null) { ctx.Result = new UnauthorizedObjectResult(new { mensaje = "Iniciá sesión para continuar" }); return; }

        var permisos = await db.Permisos.AsNoTracking().Where(p => p.UserId == id).ToListAsync();
        if (!usuario.IsAdmin && !Permite(usuario, permisos))
            ctx.Result = new ObjectResult(new { mensaje = "No tenés acceso a esta operación" }) { StatusCode = 403 };
    }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class SoloAdministradorAttribute : FiltroDeAcceso
{
    protected override bool Permite(Usuario usuario, List<PermisoModulo> permisos) => false;
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequiereModuloAttribute(string modulo, Permiso permiso) : FiltroDeAcceso
{
    protected override bool Permite(Usuario usuario, List<PermisoModulo> permisos) =>
        permisos.Any(p => p.ModuleCode == modulo && (permiso == Permiso.Ver ? p.CanView || p.CanModify : p.CanModify));
}
