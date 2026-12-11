using Microsoft.AspNetCore.Mvc;
using riglink.Services;

namespace riglink.Controllers
{
    [ApiController]
    [Route("api/debug")]
    public class DebugController : ControllerBase
    {
        private readonly MsiClient _msi;

        public DebugController(MsiClient msi) => _msi = msi;

        [HttpGet("raw")]
        public async Task<IActionResult> Raw()
        {
            var xml = await _msi.GetRawXmlAsync();
            return Content(xml, "application/xml");
        }
    

        [HttpGet("parsed")]
        public async Task<IActionResult> Parsed()
        {
            var xml = await _msi.GetRawXmlAsync();
            return Ok(MsiXmlParser.Parse(xml));
        }
    }
}