using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU07a y HU08: generar las cuotas de un mes y corregir una cuota pendiente. Módulo cuotas, permiso modificar.</summary>
[ApiController]
[Route("api/fees")]
public class CuotasController(CuotaService cuotas, IValidator<GenerarCuotasRequest> vGenerar, IValidator<EditarCuotaRequest> vEditar) : ControllerBase
{
    private const string Modulo = "cuotas";

    /// <summary>Cuotas de un mes con el nombre del residente. `period` es obligatorio (cualquier día del mes sirve, años 2000 a 2100).</summary>
    [HttpGet, RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Listar([FromQuery] string? period = null, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null, [FromQuery] string? buscar = null)
    {
        if (!DateOnly.TryParseExact(period, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var mes))
            return BadRequest(new { mensaje = string.IsNullOrWhiteSpace(period) ? "El período es obligatorio" : "El período no tiene un formato válido (aaaa-mm-dd)" });
        if (mes.Year < 2000 || mes.Year > 2100) return BadRequest(new { mensaje = "El período debe estar entre los años 2000 y 2100" });
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        return Ok(await cuotas.Listar(mes, p, t, buscar));
    }

    [HttpPost("generate"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Generar(GenerarCuotasRequest? pedido)
    {
        var v = await vGenerar.ValidateAsync(pedido ?? new GenerarCuotasRequest(null));
        if (!v.IsValid) return Invalido(v);
        var r = await cuotas.Generar(User.Id()!.Value, pedido!.Period!.Value);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPut("{id:int}"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Editar(int id, EditarCuotaRequest? pedido)
    {
        var v = await vEditar.ValidateAsync(pedido ?? new EditarCuotaRequest(null, null));
        if (!v.IsValid) return Invalido(v);
        var r = await cuotas.Editar(User.Id()!.Value, id, pedido!.DueDate!.Value, pedido.Concept!);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    private BadRequestObjectResult Invalido(FluentValidation.Results.ValidationResult v) => BadRequest(new
    {
        mensaje = v.Errors[0].ErrorMessage,
        errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
    });
}
