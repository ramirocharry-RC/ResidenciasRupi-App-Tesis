using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>HU09a, HU09b, HU09c y HU09d: impuestos y servicios, carga de períodos, pago de un cargo, "Para pagar" y cuenta corriente. Módulo impuestos.</summary>
[ApiController]
[Route("api")]
public class ImpuestosController(ImpuestoService impuestos, IValidator<CrearImpuestoServicioRequest> vServicio,
    IValidator<CargarPeriodoRequest> vCargo, IValidator<PagarCargoRequest> vPago) : ControllerBase
{
    private const string Modulo = "impuestos";

    [HttpGet("tax-services"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Listar(bool incluirInactivos = false, [FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        return error is not null ? BadRequest(new { mensaje = error }) : Ok(await impuestos.Listar(incluirInactivos, p, t));
    }

    [HttpPost("tax-services"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Crear(CrearImpuestoServicioRequest pedido)
    {
        var v = await vServicio.ValidateAsync(pedido);
        if (!v.IsValid) return Invalido(v);
        var r = await impuestos.Crear(User.Id()!.Value, pedido.BusinessUnitId!.Value, pedido.Name!, pedido.ServiceType!);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost("tax-services/{id:int}/deactivate"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Inactivar(int id)
    {
        var r = await impuestos.Inactivar(User.Id()!.Value, id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost("tax-services/{id:int}/charges"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Cargar(int id, CargarPeriodoRequest pedido)
    {
        var v = await vCargo.ValidateAsync(pedido);
        if (!v.IsValid) return Invalido(v);
        var r = await impuestos.Cargar(User.Id()!.Value, id, pedido.Period!.Value, pedido.DueDate!.Value, pedido.Amount!.Value,
            pedido.ConfirmarImporteCero);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost("charges/{id:int}/pay"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Pagar(int id, PagarCargoRequest pedido)
    {
        var v = await vPago.ValidateAsync(pedido);
        if (!v.IsValid) return Invalido(v);
        var r = await impuestos.Pagar(User.Id()!.Value, id, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet("tax-services/{id:int}/account"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> CuentaCorriente(int id)
    {
        var r = await impuestos.CuentaCorriente(id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpGet("charges/to-pay"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> ParaPagar([FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        return error is not null ? BadRequest(new { mensaje = error }) : Ok(await impuestos.ParaPagar(p, t));
    }

    /// <summary>Cada error señala su campo, con el nombre que usa el JSON del pedido (como HU12a).</summary>
    private BadRequestObjectResult Invalido(ValidationResult v) => BadRequest(new
    {
        mensaje = v.Errors[0].ErrorMessage,
        errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
    });
}
