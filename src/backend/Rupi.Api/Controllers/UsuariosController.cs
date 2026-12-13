using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[SoloAdministrador]
public class UsuariosController(UsuarioService usuarios, IValidator<CrearUsuarioRequest> vUsuario,
    IValidator<PermisoRequest> vPermiso) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Crear(CrearUsuarioRequest pedido)
    {
        var v = await vUsuario.ValidateAsync(pedido);
        if (!v.IsValid) return BadRequest(new { mensaje = v.Errors[0].ErrorMessage, errores = v.Errors.Select(e => e.ErrorMessage) });
        var r = await usuarios.Crear(User.Id()!.Value, pedido.UserName!, pedido.Password!);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPut("{id:int}/permisos")]
    public async Task<IActionResult> Permisos(int id, PermisoRequest[] permisos)
    {
        if (permisos.Any(p => p is null)) return BadRequest(new { mensaje = "El pedido de permisos tiene un elemento vacío" });
        var repetido = permisos.GroupBy(p => p.ModuleCode).FirstOrDefault(g => g.Count() > 1);
        if (repetido is not null) return BadRequest(new { mensaje = $"El módulo {repetido.Key} está repetido en el pedido" });
        foreach (var p in permisos)
        {
            var v = await vPermiso.ValidateAsync(p);
            if (!v.IsValid) return BadRequest(new { mensaje = v.Errors[0].ErrorMessage });
        }
        var r = await usuarios.AsignarPermisos(User.Id()!.Value, id, permisos);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
