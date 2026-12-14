using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU14a deshabilitar una cama y HU14b consultar camas y disponibilidad. Módulo habitaciones (RNF02).</summary>
[ApiController]
[Route("api/beds")]
public class CamasController(HabitacionService habitaciones) : ControllerBase
{
    private const string Modulo = HabitacionesController.Modulo;

    [HttpPost("{id:int}/deactivate"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Deshabilitar(int id)
    {
        var r = await habitaciones.DeshabilitarCama(User.Id()!.Value, id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet("availability"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Disponibilidad([FromQuery] int? unitId)
    {
        if (unitId is null) return BadRequest(new { mensaje = "Elegí una residencia" });
        var r = await habitaciones.Disponibilidad(unitId.Value);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet("occupancy"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Ocupacion([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        if (from is null || to is null) return BadRequest(new { mensaje = "Indicá el período: fecha desde y fecha hasta" });
        if (!Fechas.EnRango(from.Value) || !Fechas.EnRango(to.Value)) return BadRequest(new { mensaje = "Las fechas deben estar entre el 01/01/2000 y el 31/12/2100" });
        if (to.Value.DayNumber - from.Value.DayNumber + 1 > Fechas.MaximoDiasDeConsulta) return BadRequest(new { mensaje = $"El período no puede superar los {Fechas.MaximoDiasDeConsulta} días" });
        if (from > to) return BadRequest(new { mensaje = "La fecha desde no puede ser posterior a la fecha hasta" });
        var r = await habitaciones.Ocupacion(from.Value, to.Value);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
