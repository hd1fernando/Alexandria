using Microsoft.AspNetCore.Mvc;

namespace Alexandria.Controllers;

/// <summary>
/// Endpoint de health check para monitoramento da aplicação.
/// </summary>
[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Verifica se a aplicação está saudável.
    /// </summary>
    /// <returns>Status da aplicação e timestamp atual.</returns>
    [HttpGet]
    public IActionResult Check() => Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
}
