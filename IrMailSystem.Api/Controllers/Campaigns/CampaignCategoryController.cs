using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Services.Campaigns;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Models;
using IrMailSystem.Api.Helpers;

namespace IrMailSystem.Api.Controllers.Campaigns;

[ApiController]
[Route("api/campaigns/categories")]
public class CampaignCategoryController : ControllerBase
{
    private readonly ICampaignCategoryService _service;

    public CampaignCategoryController(ICampaignCategoryService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(BaseResponse<List<CampaignCategoryResponse>>), 200)]
    public async Task<IActionResult> GetAll()
    {
        var resp = await _service.GetAllAsync();
        return StatusCode(resp.Code, resp);
    }

    [HttpGet("paging")]
    [ProducesResponseType(typeof(BaseResponse<TPaging<CampaignCategoryResponse>>), 200)]
    public async Task<IActionResult> GetPaging([FromQuery] CampaignCategoryFilter filter)
    {
        var resp = await _service.GetPagingAsync(filter);
        return StatusCode(resp.Code, resp);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BaseResponse<CampaignCategoryResponse>), 200)]
    public async Task<IActionResult> GetById(int id)
    {
        var resp = await _service.GetByIdAsync(id);
        return StatusCode(resp.Code, resp);
    }

    [HttpGet("by-code/{code}")]
    [ProducesResponseType(typeof(BaseResponse<CampaignCategoryResponse>), 200)]
    public async Task<IActionResult> GetByCode(string code)
    {
        var resp = await _service.GetByCodeAsync(code);
        return StatusCode(resp.Code, resp);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BaseResponse<CampaignCategoryResponse>), 201)]
    public async Task<IActionResult> Create([FromBody] CampaignCategoryCreateRequest request)
    {
        if (!ModelState.IsValid) return BadRequest(new BaseResponse<object> { Success = false, Code = 400, Message = "Invalid model" });
        request.ActorId = HttpContext.GetUserId() ?? 0;
        var resp = await _service.CreateAsync(request);
        return StatusCode(resp.Code, resp);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(BaseResponse<CampaignCategoryResponse>), 200)]
    public async Task<IActionResult> Update(int id, [FromBody] CampaignCategoryUpdateRequest request)
    {
        if (id != request.Id) return BadRequest(new BaseResponse<object> { Success = false, Code = 400, Message = "Id mismatch" });
        if (!ModelState.IsValid) return BadRequest(new BaseResponse<object> { Success = false, Code = 400, Message = "Invalid model" });
        request.ActorId = HttpContext.GetUserId() ?? 0;
        var resp = await _service.UpdateAsync(request);
        return StatusCode(resp.Code, resp);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(typeof(BaseResponse<bool>), 200)]
    public async Task<IActionResult> Delete(int id)
    {
        var actorId = HttpContext.GetUserId() ?? 0;
        var resp = await _service.DeleteAsync(id, actorId);
        return StatusCode(resp.Code, resp);
    }
}
