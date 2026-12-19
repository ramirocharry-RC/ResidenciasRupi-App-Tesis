using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU04: movimientos de caja. Módulo caja: "modificar" para registrar, editar y anular; "ver" para el comprobante.
/// No hay DELETE: nada se borra.</summary>
[ApiController]
[Route("api/cash-movements")]
public class CajaController(CajaService caja, IValidator<MovimientoCajaRequest> validador) : ControllerBase
{
    private const string Modulo = "caja";

    /// <summary>HU05: flujo de caja de un rango de fechas (ambos extremos incluidos), filtrable por canal, cuenta bancaria, unidad, operación y moneda, con totales.
    /// `from` y `to` son obligatorios (aaaa-mm-dd, años 2000 a 2100).</summary>
    [HttpGet, RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Flujo([FromQuery] FlujoCajaConsulta c)
    {
        var r = await caja.Flujo(c);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost, RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Registrar(MovimientoCajaRequest pedido)
    {
        var invalido = await Validar(pedido);
        if (invalido is not null) return invalido;
        var r = await caja.Registrar(User.Id()!.Value, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPut("{id:int}"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Editar(int id, MovimientoCajaRequest pedido)
    {
        var invalido = await Validar(pedido);
        if (invalido is not null) return invalido;
        var r = await caja.Editar(User.Id()!.Value, id, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost("{id:int}/void"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Anular(int id)
    {
        var r = await caja.Anular(User.Id()!.Value, id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet("{id:int}/receipt"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Comprobante(int id)
    {
        var r = await caja.Comprobante(id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>Cada error señala su campo, con el nombre que usa el JSON del pedido.</summary>
    private async Task<IActionResult?> Validar(MovimientoCajaRequest pedido)
    {
        var v = await validador.ValidateAsync(pedido);
        return v.IsValid ? null : BadRequest(new
        {
            mensaje = v.Errors[0].ErrorMessage,
            errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
        });
    }
}
