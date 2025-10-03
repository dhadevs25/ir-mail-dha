using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models.Templates;
using IrMailSystem.Shared.Services.Templates;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;

namespace IrMailSystem.Api.Controllers.Templates
{
    [ApiController]
    [Route("api/template")]
    [AuthenActiveUser]
    public class TemplateController : ControllerBase
    {
        private readonly ITemplateService _templateService;

        public TemplateController(ITemplateService templateService)
        {
            _templateService = templateService;
        }

        [HttpGet("list")]
        public async Task<IActionResult> GetAll([FromQuery] TemplateFilterModel filter)
        {
            var result = await _templateService.GetAllAsync(filter);
            return Ok(result);
        }

        [HttpGet("get/{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _templateService.GetByIdAsync(id);

            if (!result.Success)
                return NotFound(result);

            return Ok(result);
        }

        [HttpGet("by-code/{code}")]
        public async Task<IActionResult> GetByCode(string code)
        {
            var result = await _templateService.GetByCodeAsync(code);
            return Ok(result);
        }

        [HttpGet("by-group/{groupId:int}")]
        public async Task<IActionResult> GetByGroupId(int groupId)
        {
            var result = await _templateService.GetByGroupIdAsync(groupId);
            return Ok(result);
        }

        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] TemplateCreateModel model)
        {
            model.ActorId = HttpContext.GetUserId() ?? 0;
            var result = await _templateService.CreateAsync(model);
            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] TemplateUpdateModel model)
        {
            model.ActorId = HttpContext.GetUserId() ?? 0;
            var result = await _templateService.UpdateAsync(model);
            return Ok(result);
        }

        [HttpDelete("delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _templateService.DeleteAsync(id, actorId);
            return Ok(result);
        }

        [HttpGet("dropdown")]
        public async Task<IActionResult> GetForDropdown([FromQuery] int? groupId = null)
        {
            if (groupId.HasValue)
            {
                var result = await _templateService.GetByGroupIdAsync(groupId.Value);
                return Ok(result);
            }
            else
            {
                var filter = new TemplateFilterModel { PageSize = 1000 };
                var result = await _templateService.GetAllAsync(filter);
                return Ok(result);
            }
        }

        [HttpPost("preview")]
        public async Task<IActionResult> Preview([FromBody] TemplatePreviewModel model)
        {
            var result = await _templateService.PreviewAsync(model);
            return Ok(result);
        }

        [HttpGet("variables/{id:int}")]
        public async Task<IActionResult> GetVariables(int id)
        {
            var result = await _templateService.GetVariablesAsync(id);
            return Ok(result);
        }

        [HttpPost("copy/{id:int}")]
        public async Task<IActionResult> Copy(int id, [FromBody] string newName)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _templateService.CopyAsync(id, newName, actorId);
            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }
    }
}