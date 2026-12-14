using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Rupi.Api.Datos;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

/// <summary>Historial de acciones (HU19). Solo lectura: no hay ninguna ruta para modificar ni borrar un registro
/// (audit_log es de solo agregado, ADR-006). Módulo auditoria, permiso ver (por defecto solo el Administrador).</summary>
[ApiController]
[Route("api/audit-log")]
[RequiereModulo("auditoria", Permiso.Ver)]
public class HistorialController(HistorialService historial, IValidator<HistorialFiltro> vFiltro, RupiDbContext db) : ControllerBase
{
    /// <summary>Opciones para elegir por nombre en los filtros (en lugar de escribir números de id): usuarios y residencias, solo id y nombre.
    /// Quien tiene "ver" en auditoría las recibe sin necesitar permisos de Usuarios ni de Residencias. Incluye las inactivas: el historial las conserva.</summary>
    [HttpGet("filters")]
    public async Task<IActionResult> Filtros()
    {
        var usuarios = await db.Usuarios.AsNoTracking().OrderBy(u => u.UserName).Select(u => new { id = u.Id, nombre = u.UserName }).ToListAsync();
        var residencias = await db.Unidades.AsNoTracking().OrderBy(u => u.Name).Select(u => new { id = u.Id, nombre = u.Name }).ToListAsync();
        return Ok(new { usuarios, residencias });
    }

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
