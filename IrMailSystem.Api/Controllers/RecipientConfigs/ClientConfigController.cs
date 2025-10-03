using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Services.RecipientConfigs;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;
using Serilog;

namespace IrMailSystem.Api.Controllers.RecipientConfigs
{
    [ApiController]
    [Route("api/client-config")]
    [AuthenActiveUser]
    public class ClientConfigController : ControllerBase
    {
        private readonly IClientConfigService _clientConfigService;

        public ClientConfigController(IClientConfigService clientConfigService)
        {
            _clientConfigService = clientConfigService;
        }

        [HttpGet("paging")]
        public async Task<IActionResult> GetPaging([FromQuery] ClientConfigFilterModel filter)
        {
            var result = await _clientConfigService.GetPagingAsync(filter);
            return Ok(result);
        }

        [HttpGet("get/{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _clientConfigService.GetByIdAsync(id);
            return Ok(result);
        }

        [HttpGet("get-by-config/{recipientConfigId:int}")]
        public async Task<IActionResult> GetByConfigId(int recipientConfigId)
        {
            var result = await _clientConfigService.GetByConfigIdAsync(recipientConfigId);
            return Ok(result);
        }

        [HttpGet("check-client-id-exists")]
        public async Task<IActionResult> IsClientIdExists([FromQuery] string clientId, [FromQuery] int recipientConfigId)
        {
            var result = await _clientConfigService.IsClientIdExistsAsync(clientId, recipientConfigId);
            return Ok(result);
        }

        [HttpPost("upsert")]
        public async Task<IActionResult> Upsert([FromBody] ClientConfigModel model)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            model.ActorId = actorId;
            var result = await _clientConfigService.UpsertAsync(model);
            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] ClientConfigModel model)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            model.ActorId = actorId;
            model.Id = null;

            var result = await _clientConfigService.UpsertAsync(model);

            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] ClientConfigModel model)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            model.ActorId = actorId;
            model.Id = id;

            var result = await _clientConfigService.UpsertAsync(model);
            return Ok(result);
        }

        [HttpDelete("delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _clientConfigService.DeleteAsync(id, actorId);
            return Ok(result);
        }

        [HttpDelete("bulk-delete")]
        public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteRequest request)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _clientConfigService.BulkDeleteAsync(request.Ids, actorId);
            return Ok(result);
        }

        [HttpPost("bulk-create")]
        public async Task<IActionResult> BulkCreate([FromBody] BulkCreateClientConfigRequest request)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            request.ActorId = actorId;
            var result = await _clientConfigService.BulkCreateAsync(request);
            return Ok(result);
        }
    }
}