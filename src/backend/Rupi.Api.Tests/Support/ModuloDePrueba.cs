using Microsoft.AspNetCore.Mvc;
using Rupi.Api.Seguridad;

namespace Rupi.Api.Tests.Support;

/// <summary>Controlador solo de prueba que representa un módulo (Caja) protegido por permisos.</summary>
[ApiController]
[Route("api/prueba/caja")]
public class CajaDePruebaController : ControllerBase
{
    [HttpGet, RequiereModulo("caja", Permiso.Ver)]
    public IActionResult Ver() => Ok();

    [HttpPost, RequiereModulo("caja", Permiso.Modificar)]
    public IActionResult Modificar() => Ok();
}

/// <summary>Endpoint solo de prueba que falla a propósito, para verificar el manejador global de errores.</summary>
[ApiController]
[Route("api/prueba/falla")]
public class FallaDePruebaController : ControllerBase
{
    [HttpGet]
    public IActionResult Falla() => throw new InvalidOperationException("detalle-interno-secreto: tabla users, columna password_hash");
}

/// <summary>Pedido solo de prueba con fecha, número y texto obligatorio, para verificar los 400 de formato.</summary>
public record FormatoDePruebaRequest(DateOnly Fecha, decimal Importe, string Nombre);

/// <summary>Endpoints solo de prueba con un parámetro de consulta numérico y un cuerpo con fecha (main todavía no tiene).</summary>
[ApiController]
[Route("api/prueba/formato")]
public class FormatoDePruebaController : ControllerBase
{
    [HttpGet]
    public IActionResult Listar(int pagina = 1) => Ok(new { pagina });

    [HttpPost]
    public IActionResult Cargar(FormatoDePruebaRequest pedido) => Ok(pedido);
}
