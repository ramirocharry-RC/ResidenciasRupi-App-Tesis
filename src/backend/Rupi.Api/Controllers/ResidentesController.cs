using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU06b Alta de residente con cama. Módulo residentes, permiso modificar (RNF02).</summary>
[ApiController]
[Route("api/residents")]
public class ResidentesController(ResidenteService residentes, IValidator<AltaResidenteRequest> validador, IValidator<NotaResidenteRequest> validadorNota,
    IValidator<ModificarResidenteRequest> validadorFicha, IValidator<CambiarCamaRequest> validadorCama) : ControllerBase
{
    public const string Modulo = "residentes";

    /// <summary>HU06c: lista y búsqueda de residentes (módulo residentes, permiso ver).</summary>
    [HttpGet, RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Listar([FromQuery] string? pagina = null, [FromQuery] string? tamano = null, [FromQuery] string? buscar = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        return Ok(await residentes.Listar(p, t, buscar));
    }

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

    private static BadRequestObjectResult Invalido(FluentValidation.Results.ValidationResult v) => new(new
    {
        mensaje = v.Errors[0].ErrorMessage,
        errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
    });

    /// <summary>HU06d: ficha del residente con su cama vigente (permiso ver).</summary>
    [HttpGet("{id:int}"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Obtener(int id)
    {
        var r = await residentes.Obtener(id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>HU06d: modifica la ficha de un residente activo (permiso modificar).</summary>
    [HttpPut("{id:int}"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Modificar(int id, ModificarResidenteRequest pedido)
    {
        var v = await validadorFicha.ValidateAsync(pedido);
        if (!v.IsValid) return Invalido(v);
        var r = await residentes.Modificar(User.Id()!.Value, id, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>HU06d: cambia de cama a una cama libre desde una fecha (permiso modificar).</summary>
    [HttpPost("{id:int}/change-bed"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> CambiarCama(int id, CambiarCamaRequest pedido)
    {
        var v = await validadorCama.ValidateAsync(pedido);
        if (!v.IsValid) return Invalido(v);
        var r = await residentes.CambiarCama(User.Id()!.Value, id, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>HU06c: observaciones del residente (permiso ver).</summary>
    [HttpGet("{id:int}/notes"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> ListarNotas(int id, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        var r = await residentes.ListarNotas(id, p, t);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>HU06c: agrega una observación (permiso modificar). Con isDebtDetail lleva importe.</summary>
    [HttpPost("{id:int}/notes"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> AgregarNota(int id, NotaResidenteRequest pedido)
    {
        var v = await validadorNota.ValidateAsync(pedido);
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await residentes.AgregarNota(User.Id()!.Value, id, pedido);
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
