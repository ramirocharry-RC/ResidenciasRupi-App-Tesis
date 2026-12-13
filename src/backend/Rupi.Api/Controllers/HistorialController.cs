using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>Historial de acciones (HU19). Solo lectura: no hay ninguna ruta para modificar ni borrar un registro
/// (audit_log es de solo agregado, ADR-006). Módulo auditoria, permiso ver (por defecto solo el Administrador).</summary>
[ApiController]
[Route("api/audit-log")]
[RequiereModulo("auditoria", Permiso.Ver)]
public class HistorialController(HistorialService historial, IValidator<HistorialFiltro> vFiltro) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Consultar([FromQuery] HistorialFiltro filtro)
    {
        var v = await vFiltro.ValidateAsync(filtro);
        if (!v.IsValid) return BadRequest(new
        {
            mensaje = v.Errors[0].ErrorMessage,
            errores = v.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage }),
        });
        var r = await historial.Consultar(filtro);
        return StatusCode(r.Estado, r.Cuerpo);
    }
}
