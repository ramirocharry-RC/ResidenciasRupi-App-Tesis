using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU07c1: consultar la cuenta corriente de un residente (cuotas, pagos y saldo). Módulo cuotas, permiso ver (la spec lo llama «cuentas»).</summary>
[ApiController]
[Route("api/residents/{id:int}/account")]
public class CuentaCorrienteController(CuentaCorrienteService cuenta) : ControllerBase
{
    [HttpGet, RequiereModulo("cuotas", Permiso.Ver)]
    public async Task<IActionResult> Consultar(int id, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        var r = await cuenta.Consultar(id, p, t);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
