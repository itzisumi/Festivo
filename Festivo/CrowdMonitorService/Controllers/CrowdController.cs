using CrowdMonitorService.Domain;
using Microsoft.AspNetCore.Mvc;

namespace CrowdMonitorService.Controllers;

[ApiController]
[Route("crowd")]
public class CrowdController : ControllerBase
{
    private readonly StageOccupancyStore _store;

    public CrowdController(StageOccupancyStore store)
    {
        _store = store;
    }

    [HttpGet("stages/{stageId}")]
    public IActionResult Get(string stageId)
    {
        var (cur, cap) = _store.Get(stageId);
        return Ok(new { StageId = stageId, Current = cur, Capacity = cap });
    }
}
