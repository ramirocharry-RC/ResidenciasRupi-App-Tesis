using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU06a1 y HU06a2 registrar reservas (modificar) y HU06a3 consultarlas (ver). Módulo reservas (RNF02).</summary>
[ApiController]
[Route("api/reservations")]
public class ReservasController(ReservaService reservas, IValidator<CrearReservaRequest> validador) : ControllerBase
{
    public const string Modulo = "reservas";

    [HttpPost, RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Registrar(CrearReservaRequest pedido)
    {
        var v = await validador.ValidateAsync(pedido);
        // Cada error señala su campo, con el nombre que usa el JSON del pedido (patrón de HU12).
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await reservas.Registrar(User.Id()!.Value, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet, RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Listar([FromQuery] int? unitId, [FromQuery] int? year, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        if (year is < 1 or > 9999) return BadRequest(new { mensaje = "El año no es válido" });
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        var r = await reservas.Listar(unitId, year, p, t);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
