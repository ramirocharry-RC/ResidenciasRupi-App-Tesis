using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU06b Alta de residente con cama. Módulo residentes, permiso modificar (RNF02).</summary>
[ApiController]
[Route("api/residents")]
public class ResidentesController(ResidenteService residentes, IValidator<AltaResidenteRequest> validador) : ControllerBase
{
    public const string Modulo = "residentes";

    [HttpPost, RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> DarDeAlta(AltaResidenteRequest pedido)
    {
        var v = await validador.ValidateAsync(pedido);
        // Cada error señala su campo (HU06b CA3), con el nombre que usa el JSON del pedido.
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await residentes.DarDeAlta(User.Id()!.Value, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>HU11: baja del residente. Con saldo pendiente responde 409 con requiereConfirmacion; se confirma enviando confirmarDeuda.</summary>
    [HttpPost("{id:int}/deactivate"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> DarDeBaja(int id, BajaResidenteRequest? pedido)
    {
        var r = await residentes.DarDeBaja(User.Id()!.Value, id, pedido?.ConfirmarDeuda ?? false);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>Listado de camas para el formulario de alta: solo libres (las ocupadas no aparecen).</summary>
    [HttpGet("available-beds"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> CamasParaAsignar([FromQuery] int? unitId)
    {
        if (unitId is null) return BadRequest(new { mensaje = "Elegí una residencia" });
        var r = await residentes.CamasParaAsignar(unitId.Value);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
