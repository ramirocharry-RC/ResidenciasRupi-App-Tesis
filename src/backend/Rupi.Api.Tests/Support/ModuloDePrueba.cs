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
