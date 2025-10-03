using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models.Templates;
using IrMailSystem.Shared.Services.Templates;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;
using Serilog;

namespace IrMailSystem.Api.Controllers.Templates
{
    [ApiController]
    [Route("api/template-group")]
    [AuthenActiveUser]
    public class TemplateGroupController : ControllerBase
    {
        private readonly ITemplateGroupService _templateGroupService;

        public TemplateGroupController(ITemplateGroupService templateGroupService, ILogger<TemplateGroupController> logger)
        {
            _templateGroupService = templateGroupService;
        }

        [HttpGet("list")]
        public async Task<IActionResult> GetAll()
        {
            var result = await _templateGroupService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("get/{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _templateGroupService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] TemplateGroupCreateModel model)
        {
            model.ActorId = HttpContext.GetUserId() ?? 0;
            var result = await _templateGroupService.CreateAsync(model);
            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpDelete("delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _templateGroupService.DeleteAsync(id, actorId);
            return Ok(result);
        }

        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] TemplateGroupUpdateModel model)
        {
            model.ActorId = HttpContext.GetUserId() ?? 0;
            var result = await _templateGroupService.UpdateAsync(model);
            return Ok(result);
        }

        [HttpPost("paging")]
        public async Task<IActionResult> GetPaging([FromBody] TemplateGroupFilterModel? filter)
        {
            var result = await _templateGroupService.GetPagingAsync(filter);
            return Ok(result);
        }

        [HttpGet("dropdown")]
        public async Task<IActionResult> GetForDropdown()
        {
            var result = await _templateGroupService.GetAllAsync();
            return Ok(result);
        }
    }
}