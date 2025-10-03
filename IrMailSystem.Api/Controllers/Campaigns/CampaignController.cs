using Microsoft.AspNetCore.Mvc;
using Hangfire;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Services.Campaigns;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Api.Controllers.Campaigns;

[ApiController]
[Route("api/campaigns")]
public class CampaignController : ControllerBase
{
    private readonly ICampaignService _campaignService;
    private readonly IExecutionService _executionService;
    private readonly IBackgroundJobClient _backgroundJobClient;

    public CampaignController(ICampaignService campaignService, IExecutionService executionService, IBackgroundJobClient backgroundJobClient)
    {
        _campaignService = campaignService;
        _executionService = executionService;
        _backgroundJobClient = backgroundJobClient;
    }

    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<CampaignResponse>>> Create([FromBody] CampaignCreateRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var created = await _campaignService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, new BaseResponse<CampaignResponse> { Data = created });
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<CampaignResponse>>> Update(int id, [FromBody] CampaignUpdateRequest request, CancellationToken ct)
    {
        if (id != request.Id) return BadRequest(new BaseResponse<object> { Success = false, Code = 400, Message = "Id mismatch" });
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var updated = await _campaignService.UpdateAsync(request);
        return Ok(new BaseResponse<CampaignResponse> { Data = updated });
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(BaseResponse<bool>), 200)]
    public async Task<ActionResult<BaseResponse<bool>>> Delete(int id, CancellationToken ct)
    {
        var actorId = HttpContext.GetUserId() ?? 0;
        var resp = await _campaignService.DeleteAsync(id, actorId);
        return StatusCode(resp.Code, resp);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<CampaignResponse>>> GetById(int id, CancellationToken ct)
    {
        var item = await _campaignService.GetByIdAsync(id);
        if (item == null) return NotFound(new BaseResponse<CampaignResponse> { Success = false, Code = 404, Message = "Not found" });
        return Ok(new BaseResponse<CampaignResponse> { Data = item });
    }

    [HttpGet]
    [ProducesResponseType(typeof(BaseResponse<TPaging<CampaignResponse>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse<TPaging<CampaignResponse>>>> Search([FromQuery] CampaignFilter filter, CancellationToken ct)
    {
        var page = filter.PageIndex <= 0 ? 1 : filter.PageIndex;
        var pageSize = filter.PageSize <= 0 ? 20 : filter.PageSize;
        var search = filter.GlobalSearch;
        var (items, total) = await _campaignService.GetPagedAsync(page, pageSize, search);

        var paging = new TPaging<CampaignResponse>
        {
            Items = items,
            TotalRecords = total,
            PageIndex = page,
            PageSize = pageSize,
            Pages = (int)Math.Ceiling(total / (double)pageSize),
            TotalRecordsPerPage = items.Count
        };

        return Ok(new BaseResponse<TPaging<CampaignResponse>> { Data = paging });
    }

    [HttpGet("code/{code}")]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<CampaignResponse>>> GetByCode(string code, CancellationToken ct)
    {
        var item = await _campaignService.GetByCodeAsync(code);
        if (item == null) return NotFound(new BaseResponse<CampaignResponse> { Success = false, Code = 404, Message = "Not found" });
        return Ok(new BaseResponse<CampaignResponse> { Data = item });
    }

    [HttpPost("{id:int}/execute")]
    [ProducesResponseType(typeof(BaseResponse<int>), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<int>>> Execute(int id, [FromBody] CampaignExecuteRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var actor = HttpContext.GetUserId()?.ToString() ?? "system";

        // TODO: Idempotency-Key xử lý với IIdempotencyStore
        var executionId = await _executionService.EnqueueAsync(id, actor, request.Mode, ct, request.Force);
        return Accepted(new BaseResponse<int> { Data = executionId });
    }

    // (khuyến nghị) Schedule riêng:
    [HttpPost("{id:int}/schedule")]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaseResponse<CampaignResponse>>> SetSchedule(int id, [FromBody] CampaignScheduleRequest req, CancellationToken ct)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var existing = await _campaignService.GetByIdAsync(id);
        if (existing == null) return NotFound(new BaseResponse<object> { Success = false, Code = 404, Message = "Not found" });

        var update = new CampaignUpdateRequest
        {
            Id = existing.Id,
            CampaignName = existing.CampaignName,
            CampaignCategoryId = existing.CampaignCategoryId,
            ContentId = existing.ContentId,
            ToConfigId = existing.ToConfigId,
            CcConfigId = existing.CcConfigId,
            BccConfigId = existing.BccConfigId,
            EmailSubject = existing.EmailSubject,
            IsScheduled = req.IsScheduled,
            ScheduledTimeUtc = req.ScheduledTimeUtc,
            TimeZoneIana = req.TimeZoneIana
        };

        // If scheduling enabled, create/replace Hangfire scheduled job and persist job id
        if (update.IsScheduled && update.ScheduledTimeUtc.HasValue)
        {
            var actor = HttpContext.GetUserId()?.ToString() ?? "system";
            // delete previous scheduled job if exists
            if (!string.IsNullOrEmpty(existing.ScheduledJobId))
            {
                try
                {
                    // prefer using injected client if it supports Delete via BackgroundJob.Delete
                    BackgroundJob.Delete(existing.ScheduledJobId);
                }
                catch { /* ignore */ }
            }

            // schedule a new job to call execution enqueue at the configured UTC time
            var scheduledAt = update.ScheduledTimeUtc.Value.ToUniversalTime();
            // IBackgroundJobClient provides Schedule(Expression<Action>, TimeSpan) as an extension; use TimeSpan delay
            var delay = scheduledAt - DateTime.UtcNow;
            var jobId = _backgroundJobClient.Schedule<IExecutionService>(
                svc => svc.EnqueueAsync(id, actor, ExecutionMode.Scheduled, false),
                delay);

            update.ScheduledJobId = jobId;
        }

        var updated = await _campaignService.UpdateAsync(update);
        return Ok(new BaseResponse<CampaignResponse> { Data = updated });
    }

    [HttpDelete("{id:int}/schedule")]
    [ProducesResponseType(typeof(BaseResponse<CampaignResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(BaseResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaseResponse<CampaignResponse>>> CancelSchedule(int id, CancellationToken ct)
    {
        var existing = await _campaignService.GetByIdAsync(id);
        if (existing == null) return NotFound(new BaseResponse<object> { Success = false, Code = 404, Message = "Not found" });

        if (!string.IsNullOrEmpty(existing.ScheduledJobId))
        {
            try { BackgroundJob.Delete(existing.ScheduledJobId); } catch { /* ignore */ }
        }

        var update = new CampaignUpdateRequest
        {
            Id = existing.Id,
            CampaignName = existing.CampaignName,
            CampaignCategoryId = existing.CampaignCategoryId,
            ContentId = existing.ContentId,
            ToConfigId = existing.ToConfigId,
            CcConfigId = existing.CcConfigId,
            BccConfigId = existing.BccConfigId,
            EmailSubject = existing.EmailSubject,
            IsScheduled = false,
            ScheduledTimeUtc = null,
            TimeZoneIana = existing.TimeZoneIana,
            ScheduledJobId = null
        };

        var updated = await _campaignService.UpdateAsync(update);
        return Ok(new BaseResponse<CampaignResponse> { Data = updated });
    }
}
