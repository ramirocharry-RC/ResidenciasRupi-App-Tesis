using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU03a: cuadro de deuda a una fecha y cumplimiento de mensualidades. HU03b: cuadro mensual de caja. Módulo informes, permiso ver. Solo lectura.</summary>
[ApiController]
[Route("api/reports")]
public class ReportesController(DeudaService deuda, CuadroMensualService mensual) : ControllerBase
{
    [HttpGet("debt"), RequiereModulo("informes", Permiso.Ver)]
    public async Task<IActionResult> Deuda([FromQuery] string? date = null, [FromQuery] string? unitId = null, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var errorFecha = DeudaService.LeerFecha(date, out var fecha);
        if (errorFecha is not null) return BadRequest(new { mensaje = errorFecha, errores = new[] { new { campo = "date", mensaje = errorFecha } } });
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        int? unidad = null;
        if (unitId is not null)
        {
            if (!int.TryParse(unitId, out var u) || u < 1) return BadRequest(new { mensaje = "La residencia no es válida", errores = new[] { new { campo = "unitId", mensaje = "La residencia no es válida" } } });
            unidad = u;
        }
        var r = await deuda.Deuda(fecha, unidad, p, t);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet("fee-compliance"), RequiereModulo("informes", Permiso.Ver)]
    public async Task<IActionResult> Cumplimiento([FromQuery] string? date = null, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var errorFecha = DeudaService.LeerFecha(date, out var fecha);
        if (errorFecha is not null) return BadRequest(new { mensaje = errorFecha, errores = new[] { new { campo = "date", mensaje = errorFecha } } });
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        var r = await deuda.Cumplimiento(fecha, p, t);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet("monthly"), RequiereModulo("informes", Permiso.Ver)]
    public async Task<IActionResult> Mensual([FromQuery] string? period = null, [FromQuery] string? unitId = null, [FromQuery] string? type = null)
    {
        var errorPeriodo = CuadroMensualService.LeerPeriodo(period, out var desde);
        if (errorPeriodo is not null) return BadRequest(new { mensaje = errorPeriodo, errores = new[] { new { campo = "period", mensaje = errorPeriodo } } });
        int? unidad = null;
        if (!string.IsNullOrWhiteSpace(unitId))
        {
            if (!int.TryParse(unitId, out var u) || u < 1) return BadRequest(new { mensaje = "La residencia no es válida", errores = new[] { new { campo = "unitId", mensaje = "La residencia no es válida" } } });
            unidad = u;
        }
        bool? ingreso = null;
        if (!string.IsNullOrWhiteSpace(type))
        {
            var t = type.Trim().ToLowerInvariant();
            if (t is not ("ingreso" or "egreso")) return BadRequest(new { mensaje = "El tipo debe ser ingreso o egreso", errores = new[] { new { campo = "type", mensaje = "El tipo debe ser ingreso o egreso" } } });
            ingreso = t == "ingreso";
        }
        var r = await mensual.Mensual(desde, unidad, ingreso);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
