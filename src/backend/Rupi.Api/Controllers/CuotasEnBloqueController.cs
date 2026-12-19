using System.Globalization;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU02b: actualizar la cuota de la ficha de varios residentes y las cuotas pendientes del mes elegido. Módulo cuotas: el listado previo pide ver; actualizar, modificar.</summary>
[ApiController]
[Route("api/residents/fee-bulk-update")]
public class CuotasEnBloqueController(CuotaService cuotas, IValidator<ActualizarCuotasEnBloqueRequest> validador) : ControllerBase
{
    private const string Modulo = "cuotas";

    [HttpGet("preview"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> VistaPrevia([FromQuery] string? currentAmount = null, [FromQuery] string? period = null, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        if (!decimal.TryParse(currentAmount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var actual) || actual <= 0
            || actual > AltaResidenteValidator.CuotaMaxima || decimal.Round(actual, 2) != actual)
            return BadRequest(new { mensaje = string.IsNullOrWhiteSpace(currentAmount) ? "El valor actual de la cuota es obligatorio" : "El valor actual de la cuota no es válido (mayor a 0, hasta 2 decimales)" });
        DateOnly? mes = null;
        if (!string.IsNullOrEmpty(period))
        {
            mes = PeriodoEnBloque.Leer(period);
            if (mes is null) return BadRequest(new { mensaje = "El período no es válido (aaaa-mm-dd, años 2000 a 2100)" });
        }
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        return Ok(await cuotas.VistaPreviaEnBloque(actual, mes, p, t));
    }

    [HttpPost, RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Actualizar(ActualizarCuotasEnBloqueRequest? pedido)
    {
        var v = await validador.ValidateAsync(pedido ?? new ActualizarCuotasEnBloqueRequest(null, null, null, null));
        if (!v.IsValid)
            return BadRequest(new
            {
                mensaje = v.Errors[0].ErrorMessage,
                errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
            });
        var r = await cuotas.ActualizarEnBloque(User.Id()!.Value, pedido!.CurrentAmount!.Value, pedido.NewAmount!.Value, pedido.ExpectedIds!, PeriodoEnBloque.Leer(pedido.Period)!.Value);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
