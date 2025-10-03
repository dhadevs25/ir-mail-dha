using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Services.Campaigns;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Api.Controllers.Executions;

[ApiController]
[Route("api/executions")]
public class ExecutionController : ControllerBase
{
    private readonly IExecutionService _executionService;

    public ExecutionController(IExecutionService executionService)
    {
        _executionService = executionService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<int>), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<int>>> Enqueue([FromBody] EnqueueExecutionRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var actor = HttpContext.GetUserId()?.ToString() ?? "system";

        // TODO: Idempotency-Key -> IIdempotencyStore.CheckAndLock(key)

        var execId = await _executionService.EnqueueAsync(request.CampaignId, actor, request.Mode, ct, request.Force);
        return Accepted(new BaseResponse<int> { Data = execId });
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BaseResponse<CampaignExecutionStatsResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<CampaignExecutionStatsResponse>>> GetStats(int id, CancellationToken ct)
    {
        var stats = await _executionService.GetStatsAsync(id, ct);
        return Ok(new BaseResponse<CampaignExecutionStatsResponse> { Data = stats });
    }


    [HttpGet("paging")]
    [ProducesResponseType(typeof(BaseResponse<TPaging<CampaignExecutionResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<TPaging<CampaignExecutionResponse>>>> GetPagingPage([FromQuery] CampaignExecutionFilter filter, CancellationToken ct)
    {
        var resp = await _executionService.GetPagingAsync(filter, ct);
        return Ok(resp);
    }

    [HttpGet("{id:int}/details")]
    [ProducesResponseType(typeof(BaseResponse<TPaging<CampaignExecutionDetailResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<TPaging<CampaignExecutionDetailResponse>>>> Details(int id, [FromQuery] CampaignExecutionDetailFilter filter, CancellationToken ct)
    {
        if (filter == null) filter = new CampaignExecutionDetailFilter();
        // Ensure execution id is respected (controller route param overrides query)
        filter.ExecutionId = id;
        var resp = await _executionService.GetDetailsPagingAsync(id, filter, ct);
        if (!resp.Success) return StatusCode(500, resp);
        return Ok(resp);
    }

    [HttpPost("{id:int}/retry")]
    [ProducesResponseType(typeof(BaseResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<bool>>> Retry(int id, [FromBody] RetryExecutionRequest request, CancellationToken ct)
    {
        await _executionService.RetryFailedAsync(id, request?.DetailIds, ct);
        return Ok(new BaseResponse<bool> { Data = true });
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(BaseResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<bool>>> Cancel(int id, CancellationToken ct)
    {
        await _executionService.UpdateExecutionStatusAsync(id, ExecutionStatus.Canceled, DateTime.UtcNow);
        return Ok(new BaseResponse<bool> { Data = true });
    }

    [HttpPost("{id:int}/pause")]
    [ProducesResponseType(typeof(BaseResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<bool>>> Pause(int id, CancellationToken ct)
    {
        await _executionService.PauseAsync(id, ct);
        return Ok(new BaseResponse<bool> { Data = true });
    }

    [HttpPost("{id:int}/resume")]
    [ProducesResponseType(typeof(BaseResponse<bool>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<bool>>> Resume(int id, CancellationToken ct)
    {
        await _executionService.ResumeAsync(id, ct);
        return Ok(new BaseResponse<bool> { Data = true });
    }
}
