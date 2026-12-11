using Microsoft.AspNetCore.Mvc;
using riglink.Models;
using riglink.Services;

namespace riglink.Controllers;

[ApiController]
[Route("api/snapshot")]
public class SnapshotController : ControllerBase
{
    private readonly SnapshotService _service;

    public SnapshotController(SnapshotService service) => _service = service;

    [HttpGet]
    public Task<DashboardSnapshot> Get(CancellationToken ct)
        => _service.GetAsync(ct);
}