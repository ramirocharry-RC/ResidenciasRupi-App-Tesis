using Microsoft.AspNetCore.Mvc;

namespace Rupi.Api.Controllers;

[ApiController]
[Route("api/estado")]
public class EstadoController : ControllerBase
{
    [HttpGet]
    public IActionResult Obtener() => Ok(new { estado = "ok", sistema = "Residencias Rupi" });
}
