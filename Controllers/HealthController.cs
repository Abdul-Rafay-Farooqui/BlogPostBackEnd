using Microsoft.AspNetCore.Mvc;

namespace BlogAppBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { status = "OK", timestamp = DateTime.UtcNow });
    }
}