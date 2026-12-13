using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Datos;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>Ficha de empleados (HU16). Módulo "empleados": ver para consultar, modificar para guardar e inactivar.</summary>
[ApiController]
[Route("api/empleados")]
public class EmpleadosController(EmpleadoService empleados, IValidator<EmpleadoRequest> validador) : ControllerBase
{
    private const string Modulo = "empleados";

    [HttpGet, RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Listar([FromQuery] string? pagina = null, [FromQuery] string? tamano = null, [FromQuery] string? buscar = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        if (error is not null) return BadRequest(new { mensaje = error });
        var lista = await empleados.Listar(p, t, buscar);
        return Ok(new ListaPaginada<object>(lista.Items.Select(Vista).ToList(), lista.Total, lista.Pagina, lista.Tamano));
    }

    [HttpGet("{id:int}"), RequiereModulo(Modulo, Permiso.Ver)]
    public async Task<IActionResult> Ver(int id)
    {
        var e = await empleados.Buscar(id);
        return e is null ? NotFound(new { mensaje = "El empleado no existe" }) : Ok(Vista(e));
    }

    [HttpPost, RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Crear(EmpleadoRequest pedido)
    {
        var invalido = await Validar(pedido);
        if (invalido is not null) return invalido;
        var r = await empleados.Crear(User.Id()!.Value, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPut("{id:int}"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Modificar(int id, EmpleadoRequest pedido)
    {
        var invalido = await Validar(pedido);
        if (invalido is not null) return invalido;
        var r = await empleados.Modificar(User.Id()!.Value, id, pedido);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    [HttpPost("{id:int}/inactivar"), RequiereModulo(Modulo, Permiso.Modificar)]
    public async Task<IActionResult> Inactivar(int id)
    {
        var r = await empleados.Inactivar(User.Id()!.Value, id);
        return StatusCode(r.Estado, r.Cuerpo);
    }

    /// <summary>Señala cada campo con error (nombre del campo como lo envía la interfaz) para mostrarlo junto al campo.</summary>
    private async Task<IActionResult?> Validar(EmpleadoRequest pedido)
    {
        var v = await validador.ValidateAsync(pedido);
        if (v.IsValid) return null;
        return BadRequest(new
        {
            mensaje = v.Errors[0].ErrorMessage,
            errores = v.Errors.Select(e => new { campo = Campo(e.PropertyName), mensaje = e.ErrorMessage })
        });
    }

    private static string Campo(string propiedad) =>
        string.IsNullOrEmpty(propiedad) ? propiedad : char.ToLowerInvariant(propiedad[0]) + propiedad[1..];

    private static object Vista(Empleado e) => new
    {
        id = e.Id, firstName = e.FirstName, lastName = e.LastName, documentNumber = e.DocumentNumber,
        phone = e.Phone, position = e.Position, isActive = e.IsActive
    };
}
