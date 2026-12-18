using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

/// <summary>
/// Endpoint raiz que expõe informações básicas da API.
/// </summary>
[ApiController]
[Route("")]
public class RootController : ControllerBase
{
    /// <summary>
    /// Retorna informações básicas sobre a API Alexandria.
    /// </summary>
    /// <returns>Nome, versão e timestamp atual da API.</returns>
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        name = "Alexandria API",
        version = "1.0.0",
        timestamp = DateTime.UtcNow
    });
}
