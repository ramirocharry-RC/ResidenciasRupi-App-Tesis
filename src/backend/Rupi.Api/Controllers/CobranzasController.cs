using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU07b1: registrar la cobranza de un residente. Módulo cuotas (la spec lo llama «cuentas»), permiso modificar; no pide además permiso de caja.</summary>
[ApiController]
[Route("api/residents/{id:int}/collections")]
public class CobranzasController(CobranzaService cobranzas, IValidator<CobranzaRequest> validador) : ControllerBase
{
    [HttpPost, RequiereModulo("cuotas", Permiso.Modificar)]
    public async Task<IActionResult> Registrar(int id, CobranzaRequest? pedido)
    {
        var v = await validador.ValidateAsync(pedido ?? new CobranzaRequest(null, null, null, null, null, null, null, null, null));
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await cobranzas.Registrar(User.Id()!.Value, id, pedido!);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>Datos para armar el formulario de cobranza (permiso ver en cuotas): no abre configuración ni caja.</summary>
    [HttpGet("context"), RequiereModulo("cuotas", Permiso.Ver)]
    public async Task<IActionResult> Contexto(int id)
    {
        var r = await cobranzas.Contexto(id);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
