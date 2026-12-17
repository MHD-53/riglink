using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using riglink.Options;

[ApiController]
[Route("api/[controller]")]
public class ConfigController : ControllerBase
{
    private readonly DashboardOptions _options;

    public ConfigController(IOptionsSnapshot<DashboardOptions> options)
    {
        _options = options.Value;
    }

    [HttpGet]
    public IActionResult Get()
    {
        var interval = Math.Clamp(_options.RefreshIntervalMs, 500, 60000);
        return Ok(new { refreshIntervalMs = interval });
    }
}