using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;
using Rupi.Api.Servicios;

namespace Rupi.Api.Controllers;

// Configuración (HU17a, HU17b): controladores finos. Mantener los catálogos exige "modificar" en el módulo
// configuracion; verlos exige "ver". Las listas que usa Caja también las puede leer quien tiene permiso en Caja.

internal static class Validacion
{
    public static async Task<IActionResult?> Revisar<T>(this ControllerBase c, IValidator<T> v, T? pedido)
    {
        if (pedido is null) return c.BadRequest(new { mensaje = "El pedido está vacío" });
        var r = await v.ValidateAsync(pedido);
        // Cada error señala su campo con el nombre del JSON del pedido, para mostrarlo junto al campo en P-11.
        return r.IsValid ? null : c.BadRequest(new
        {
            mensaje = r.Errors[0].ErrorMessage,
            errores = r.Errors.Select(e => new { campo = JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName), mensaje = e.ErrorMessage })
        });
    }

    public static IActionResult Responder(this ControllerBase c, Resultado r) => c.StatusCode(r.Estado, r.Cuerpo);
}

[ApiController]
[Route("api/cash-operation-groups")]
public class GruposOperacionController(ConfiguracionService config) : ControllerBase
{
    [HttpGet, RequiereModulo("configuracion", Permiso.Ver)]
    public async Task<IActionResult> Listar([FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        return error is not null ? BadRequest(new { mensaje = error }) : Ok(await config.ListaGrupos(p, t));
    }

    [HttpGet("disponibles"), RequiereAlgunModulo(Permiso.Ver, "configuracion", "caja")]
    public async Task<IActionResult> Disponibles() => Ok(await config.Grupos(soloDisponibles: true));

    [HttpPost, RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Crear(CrearGrupoRequest? pedido, [FromServices] IValidator<CrearGrupoRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.CrearGrupo(User.Id()!.Value, pedido!));

    [HttpPut("{id:int}"), RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Editar(int id, EditarGrupoRequest? pedido, [FromServices] IValidator<EditarGrupoRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.EditarGrupo(User.Id()!.Value, id, pedido!));
}

[ApiController]
[Route("api/cash-operations")]
public class OperacionesCajaController(ConfiguracionService config) : ControllerBase
{
    [HttpGet, RequiereModulo("configuracion", Permiso.Ver)]
    public async Task<IActionResult> Listar([FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        return error is not null ? BadRequest(new { mensaje = error }) : Ok(await config.ListaOperaciones(p, t));
    }

    [HttpGet("disponibles"), RequiereAlgunModulo(Permiso.Ver, "configuracion", "caja")]
    public async Task<IActionResult> Disponibles() => Ok(await config.Operaciones(soloDisponibles: true));

    [HttpPost, RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Crear(CrearOperacionRequest? pedido, [FromServices] IValidator<CrearOperacionRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.CrearOperacion(User.Id()!.Value, pedido!));

    [HttpPut("{id:int}"), RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Editar(int id, EditarOperacionRequest? pedido, [FromServices] IValidator<EditarOperacionRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.EditarOperacion(User.Id()!.Value, id, pedido!));

    [HttpDelete("{id:int}"), RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Borrar(int id) => this.Responder(await config.BorrarOperacion(User.Id()!.Value, id));
}

[ApiController]
[Route("api/currencies")]
public class MonedasController(ConfiguracionService config) : ControllerBase
{
    [HttpGet, RequiereAlgunModulo(Permiso.Ver, "configuracion", "caja")]
    public async Task<IActionResult> Listar() => Ok(await config.Monedas());

    [HttpPost, RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Crear(MonedaRequest? pedido, [FromServices] IValidator<MonedaRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.CrearMoneda(User.Id()!.Value, pedido!));

    [HttpPut("{id:int}"), RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Editar(int id, MonedaRequest? pedido, [FromServices] IValidator<MonedaRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.EditarMoneda(User.Id()!.Value, id, pedido!));

    [HttpDelete("{id:int}"), RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Borrar(int id) => this.Responder(await config.BorrarMoneda(id));
}

[ApiController]
[Route("api/bank-accounts")]
public class CuentasBancariasController(ConfiguracionService config) : ControllerBase
{
    [HttpGet, RequiereModulo("configuracion", Permiso.Ver)]
    public async Task<IActionResult> Listar([FromQuery] string? pagina = null, [FromQuery] string? tamano = null)
    {
        var (p, t, error) = Paginacion.Leer(pagina, tamano);
        return error is not null ? BadRequest(new { mensaje = error }) : Ok(await config.ListaCuentas(p, t));
    }

    [HttpGet("disponibles"), RequiereAlgunModulo(Permiso.Ver, "configuracion", "caja")]
    public async Task<IActionResult> Disponibles() => Ok(await config.CuentasBancarias(soloDisponibles: true));

    [HttpPost, RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Crear(CrearCuentaBancariaRequest? pedido, [FromServices] IValidator<CrearCuentaBancariaRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.CrearCuentaBancaria(User.Id()!.Value, pedido!));

    [HttpPut("{id:int}"), RequiereModulo("configuracion", Permiso.Modificar)]
    public async Task<IActionResult> Editar(int id, EditarCuentaBancariaRequest? pedido, [FromServices] IValidator<EditarCuentaBancariaRequest> v) =>
        await this.Revisar(v, pedido) ?? this.Responder(await config.EditarCuentaBancaria(User.Id()!.Value, id, pedido!));
}

/// <summary>Menú lateral (HU17b CA3): los menús no tienen entidad propia; se arman con los módulos que el usuario
/// tiene permitidos (HU01c), leídos de la base en cada llamada, así un cambio de permisos rige sin volver a ingresar.</summary>
[ApiController]
[Route("api/menu")]
public class MenuController(UsuarioService usuarios, Rupi.Api.Datos.RupiDbContext db) : ControllerBase
{
    [HttpGet, UsuarioActivo]
    public async Task<IActionResult> Ver()
    {
        var id = User.Id()!.Value;
        var esAdministrador = (await db.Usuarios.FindAsync(id))!.IsAdmin;
        var modulos = (await usuarios.Modulos(id)).Select(p => new { moduleCode = p.ModuleCode, canView = p.CanView, canModify = p.CanModify });
        return Ok(new { esAdministrador, modulos });
    }
}
