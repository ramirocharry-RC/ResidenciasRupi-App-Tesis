using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU14a Gestionar habitaciones. Módulo habitaciones, permiso modificar (RNF02).</summary>
[ApiController]
[Route("api/rooms")]
public class HabitacionesController(HabitacionService habitaciones, IValidator<CrearHabitacionRequest> vCrear,
    IValidator<ModificarHabitacionRequest> vModificar) : ControllerBase
{
    public const string Modulo = "habitaciones";

    [HttpPost, RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Crear(CrearHabitacionRequest pedido)
    {
        var v = await vCrear.ValidateAsync(pedido);
        if (!v.IsValid) return BadRequest(new { mensaje = v.Errors[0].ErrorMessage, errores = v.Errors.Select(e => e.ErrorMessage) });
        var r = await habitaciones.Crear(User.Id()!.Value, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPut("{id:int}"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Modificar(int id, ModificarHabitacionRequest pedido)
    {
        var v = await vModificar.ValidateAsync(pedido);
        if (!v.IsValid) return BadRequest(new { mensaje = v.Errors[0].ErrorMessage, errores = v.Errors.Select(e => e.ErrorMessage) });
        var r = await habitaciones.Modificar(User.Id()!.Value, id, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
