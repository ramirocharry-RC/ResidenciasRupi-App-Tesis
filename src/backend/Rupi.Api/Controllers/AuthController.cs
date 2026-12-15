using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Datos;
using Microsoft.AspNetCore.RateLimiting;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(UsuarioService usuarios, TokenService tokens, RupiDbContext db, ILoggerFactory logs, IConfiguration config) : ControllerBase
{
    public const string NombreCookie = "rupi_token";

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest pedido)
    {
        // Sin hashear una contraseña gigante (cuesta CPU): el máximo es el mismo que al crear el usuario (ASVS V2.1.2).
        if ((pedido.Password?.Length ?? 0) > 128) return BadRequest(new { mensaje = "La contraseña admite hasta 128 caracteres" });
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
        // El token va solo en una cookie HttpOnly: el JavaScript de la página no lo puede leer (ni ante un XSS).
        Response.Cookies.Append(NombreCookie, tokens.Crear(u), new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = Request.IsHttps, Path = "/api",
            MaxAge = TimeSpan.FromMinutes(int.TryParse(config["Jwt:Minutos"], out var m) ? m : 60),
        });
        return Ok(new { usuario = u.UserName, esAdministrador = u.IsAdmin, modulos });
    }

    /// <summary>Restaurar la sesión al recargar el navegador (F5): la cookie HttpOnly sigue vigente pero el JavaScript no puede leerla,
    /// así que la pantalla pregunta quién es y qué permisos tiene. Sin sesión (sin cookie, token vencido, revocado, falso o de un usuario
    /// inactivo) responde 200 con autenticado=false y no un 401: abrir la aplicación sin sesión es lo normal y no debe dejar un error
    /// rojo en la consola del navegador.</summary>
    [HttpGet("sesion")]
    public async Task<IActionResult> Sesion()
    {
        var id = User.Id();
        var u = id is null ? null : await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (u is null) return Ok(new { autenticado = false });
        var modulos = (await usuarios.Modulos(u.Id)).Select(p => new { moduleCode = p.ModuleCode, canView = p.CanView, canModify = p.CanModify });
        return Ok(new { autenticado = true, usuario = u.UserName, esAdministrador = u.IsAdmin, modulos });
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
        Response.Cookies.Delete(NombreCookie, new CookieOptions { Path = "/api", HttpOnly = true, SameSite = SameSiteMode.Strict, Secure = Request.IsHttps });
        return NoContent();
    }
}
