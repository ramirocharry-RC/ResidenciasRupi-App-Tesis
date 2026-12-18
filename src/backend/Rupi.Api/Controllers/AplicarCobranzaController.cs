using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU07b2: aplicar una cobranza a cuotas pendientes de su residente. Módulo cuotas, permiso modificar. No aplica solo: la persona elige cuotas e importes.</summary>
[ApiController]
[Route("api/collections/{id:int}/apply")]
public class AplicarCobranzaController(CobranzaService cobranzas, IValidator<AplicarCobranzaRequest> validador) : ControllerBase
{
    [HttpGet, RequiereModulo("cuotas", Permiso.Ver)]
    public async Task<IActionResult> Contexto(int id)
    {
        var r = await cobranzas.ContextoAplicar(id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost, RequiereModulo("cuotas", Permiso.Modificar)]
    public async Task<IActionResult> Aplicar(int id, AplicarCobranzaRequest? pedido)
    {
        var v = await validador.ValidateAsync(pedido ?? new AplicarCobranzaRequest(null));
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await cobranzas.Aplicar(User.Id()!.Value, id, pedido!);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
