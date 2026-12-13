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
