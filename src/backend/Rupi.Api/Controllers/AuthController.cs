using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Datos;
using Microsoft.AspNetCore.RateLimiting;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(UsuarioService usuarios, TokenService tokens, RupiDbContext db, ILoggerFactory logs) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest pedido)
    {
        var u = await usuarios.Autenticar(pedido.UserName, pedido.Password);
        // Mensaje genérico: no revela si falló el usuario o la contraseña.
        if (u is null)
        {
            // Evento de seguridad: usuario recortado y sin caracteres de control (evita inyectar líneas falsas en el registro).
            var nombre = new string((pedido.UserName ?? "").Where(c => !char.IsControl(c)).Take(40).ToArray());
            logs.CreateLogger("Rupi.Seguridad").LogWarning("login_fallido usuario={Usuario} ip={Ip}", nombre, HttpContext.Connection.RemoteIpAddress);
            return Unauthorized(new { mensaje = "Usuario o contraseña incorrectos" });
        }

        var modulos = (await usuarios.Modulos(u.Id))
            .Select(p => new { moduleCode = p.ModuleCode, canView = p.CanView, canModify = p.CanModify });
        return Ok(new { token = tokens.Crear(u), usuario = u.UserName, esAdministrador = u.IsAdmin, modulos });
    }

    /// <summary>Cerrar sesión: el token deja de valer en el servidor, no solo en el navegador.</summary>
    [Authorize, HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var jti = User.FindFirst("jti")?.Value;
        if (jti is null) return Unauthorized();
        var vence = DateTimeOffset.FromUnixTimeSeconds(long.Parse(User.FindFirst("exp")!.Value)).UtcDateTime;
        // La columna es timestamp sin zona (como el resto del esquema): se guarda la hora UTC sin marca de zona.
        var ahora = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        vence = DateTime.SpecifyKind(vence, DateTimeKind.Unspecified);
        db.TokensRevocados.RemoveRange(db.TokensRevocados.Where(t => t.ExpiresAt < ahora)); // limpieza de los ya vencidos
        db.TokensRevocados.Add(new TokenRevocado { Jti = jti, ExpiresAt = vence });
        await db.SaveChangesAsync();
        return NoContent();
    }
}
