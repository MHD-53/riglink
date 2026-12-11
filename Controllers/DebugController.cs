using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using riglink.Options;
using riglink.Services;

namespace riglink.Controllers;

[ApiController]
[Route("api/debug")]
public class DebugController : ControllerBase
{
    private readonly MsiClient _msi;
    private readonly DashboardOptions _dash;

    public DebugController(MsiClient msi, IOptions<DashboardOptions> dash)
    {
        _msi = msi;
        _dash = dash.Value;
    }

    [HttpGet("raw")]
    public async Task<IActionResult> Raw()
        => Content(await _msi.GetRawXmlAsync(), "application/xml");

    [HttpGet("parsed")]
    public async Task<IActionResult> Parsed()
        => Ok(MsiXmlParser.Parse(await _msi.GetRawXmlAsync()));

    [HttpGet("snapshot")]
    public async Task<IActionResult> Snapshot()
    {
        var sensors = MsiXmlParser.Parse(await _msi.GetRawXmlAsync());

        double totalRamMb =
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0;

        return Ok(SnapshotMapper.Build(sensors, _dash.GpuNumber, totalRamMb));
    }
}