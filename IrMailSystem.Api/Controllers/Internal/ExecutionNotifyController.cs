using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using IrMailSystem.Api.Hubs;
using IrMailSystem.Shared.Models.Campaigns;

namespace IrMailSystem.Api.Controllers.Internal;

[ApiController]
[Route("api/internal/executions/{executionId:int}/events")]
public class ExecutionNotifyController : ControllerBase
{
    private readonly IHubContext<ExecutionHub> _hub;
    private readonly IConfiguration _config;

    public ExecutionNotifyController(IHubContext<ExecutionHub> hub, IConfiguration config)
    {
        _hub = hub;
        _config = config;
    }

    [HttpPost]
    public async Task<IActionResult> Notify(int executionId, [FromBody] ExecutionStatusDto dto)
    {
        // Basic internal auth: check header X-Internal-Key matches config value (improve for prod)
        var key = Request.Headers["X-Internal-Key"].FirstOrDefault();
        var expected = _config["Internal:Key"];
        if (string.IsNullOrEmpty(expected) || key != expected)
            return Forbid();

        // Broadcast to group
        await _hub.Clients.Group($"exec:{executionId}").SendAsync("ExecutionUpdated", dto);
        return Ok();
    }
}
