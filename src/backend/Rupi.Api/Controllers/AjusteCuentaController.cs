using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU15: cargar a mano un descuento o un interés en la cuenta corriente de un residente. Módulo cuotas (la spec lo llama «cuentas»), permiso modificar.</summary>
[ApiController]
[Route("api/residents/{id:int}/entries")]
public class AjusteCuentaController(AjusteCuentaService ajustes, IValidator<AjusteCuentaRequest> validador) : ControllerBase
{
    [HttpPost, RequiereModulo("cuotas", Permiso.Modificar)]
    public async Task<IActionResult> Registrar(int id, AjusteCuentaRequest? pedido)
    {
        var v = await validador.ValidateAsync(pedido ?? new AjusteCuentaRequest(null, null, null, null));
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await ajustes.Registrar(User.Id()!.Value, id, pedido!);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
