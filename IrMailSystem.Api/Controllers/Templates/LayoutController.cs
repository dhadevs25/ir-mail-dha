using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Templates;
using IrMailSystem.Shared.Services.Templates;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;

namespace IrMailSystem.Api.Controllers.Templates
{
    [ApiController]
    [Route("api/layout")]
    [AuthenActiveUser]
    public class LayoutController : ControllerBase
    {
        private readonly ILayoutService _layoutService;
        private readonly ILogger<LayoutController> _logger;

        public LayoutController(ILayoutService layoutService, ILogger<LayoutController> logger)
        {
            _layoutService = layoutService;
            _logger = logger;
        }

        [HttpGet("list")]
        public async Task<IActionResult> GetAll()
        {
            var result = await _layoutService.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("get/{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _layoutService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpPost("upsert")]
        public async Task<IActionResult> Upsert([FromBody] LayoutCreateModel model)
        {
            var result = await _layoutService.CreateAsync(model);
            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpDelete("delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _layoutService.DeleteAsync(id, actorId);
            return Ok(result);
        }

        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] LayoutCreateModel model)
        {
            var result = await _layoutService.CreateAsync(model);
            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] LayoutUpdateModel model)
        {
            var result = await _layoutService.UpdateAsync(model);
            return Ok(result);
        }

        [HttpGet("dropdown")]
        public async Task<IActionResult> GetForDropdown()
        {
            var result = await _layoutService.GetAllAsync();
            return Ok(result);
        }
    }
}