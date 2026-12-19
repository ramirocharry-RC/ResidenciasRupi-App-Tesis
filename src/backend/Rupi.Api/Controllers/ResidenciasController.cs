using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU12a y HU12b: residencias y kioscos (unidades de negocio). Módulo residencias.</summary>
[ApiController]
[Route("api/business-units")]
public class ResidenciasController(ResidenciaService residencias, IValidator<CrearUnidadRequest> validador) : ControllerBase
{
    /// <summary>Quien tiene "ver" en caja o en impuestos también la lista (elige la unidad del movimiento o del pago); solo lee, no crea ni inactiva.</summary>
    [HttpGet, RequiereAlgunModulo(Permiso.Ver, "residencias", "caja", "impuestos")]
    public async Task<IActionResult> Listar(bool incluirInactivas = false, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null, [FromQuery] string? buscar = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        return Ok(await residencias.Listar(incluirInactivas, p, t, buscar));
    }

    [HttpGet("{id:int}"), RequiereModulo("residencias", Permiso.Ver)]
    public async Task<IActionResult> Obtener(int id)
    {
        var r = await residencias.Obtener(id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost, RequiereModulo("residencias", Permiso.Modificar)]
    public async Task<IActionResult> Crear(CrearUnidadRequest pedido)
    {
        var v = await validador.ValidateAsync(pedido);
        // Cada error señala su campo (HU12a CA3), con el nombre que usa el JSON del pedido.
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await residencias.Crear(User.Id()!.Value, pedido.Name!, pedido.UnitType!);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost("{id:int}/deactivate"), RequiereModulo("residencias", Permiso.Modificar)]
    public async Task<IActionResult> Inactivar(int id)
    {
        var r = await residencias.Inactivar(User.Id()!.Value, id);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
