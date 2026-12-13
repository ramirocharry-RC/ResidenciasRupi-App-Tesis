using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(UsuarioService usuarios, TokenService tokens) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginRequest pedido)
    {
        var u = await usuarios.Autenticar(pedido.UserName, pedido.Password);
        // Mensaje genérico: no revela si falló el usuario o la contraseña.
        if (u is null) return Unauthorized(new { mensaje = "Usuario o contraseña incorrectos" });

        var modulos = (await usuarios.Modulos(u.Id))
            .Select(p => new { moduleCode = p.ModuleCode, canView = p.CanView, canModify = p.CanModify });
        return Ok(new { token = tokens.Crear(u), usuario = u.UserName, esAdministrador = u.IsAdmin, modulos });
    }
}
