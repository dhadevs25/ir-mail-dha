using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Services.RecipientConfigs;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;
using Serilog;

namespace IrMailSystem.Api.Controllers.RecipientConfigs
{
    [ApiController]
    [Route("api/recipient-config")]
    [AuthenActiveUser]
    public class RecipientConfigController : ControllerBase
    {
        private readonly IRecipientConfigService _recipientConfigService;

        public RecipientConfigController(IRecipientConfigService recipientConfigService, ILogger<RecipientConfigController> logger)
        {
            _recipientConfigService = recipientConfigService;
        }

        [HttpGet("list")]
        public async Task<IActionResult> GetAll([FromQuery] RecipientConfigFilterModel filter)
        {
            var result = await _recipientConfigService.GetAllAsync(filter);
            return Ok(result);
        }

        [HttpGet("paging")]
        public async Task<IActionResult> GetPaging([FromQuery] RecipientConfigFilterModel filter)
        {
            var result = await _recipientConfigService.GetPagingAsync(filter);
            return Ok(result);
        }

        [HttpGet("get/{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _recipientConfigService.GetByIdAsync(id);

            return Ok(result);
        }

        [HttpGet("get-by-code/{configCode}")]
        public async Task<IActionResult> GetByCode(string configCode)
        {
            Log.Information("Getting recipient config by code: {Code}", configCode);
            var result = await _recipientConfigService.GetByCodeAsync(configCode);

            return Ok(result);
        }

        [HttpGet("get-by-type/{configType}")]
        public async Task<IActionResult> GetByType(string configType)
        {
            var result = await _recipientConfigService.GetByTypeAsync(configType);
            return Ok(result);
        }

        [HttpGet("get-base-config/{configType}")]
        public async Task<IActionResult> GetBaseConfigByType(string configType)
        {
            var result = await _recipientConfigService.GetBaseConfigByTypeAsync(configType);

            return Ok(result);
        }

        /// <summary>
        /// Tạo mới hoặc cập nhật recipient config - kiểm tra Id để quyết định create hay update
        /// </summary>
        [HttpPost("upsert")]
        public async Task<IActionResult> Upsert([FromBody] RecipientConfigModel model)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            model.ActorId = actorId;

            var result = await _recipientConfigService.UpsertAsync(model);

            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] RecipientConfigModel model)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            model.ActorId = actorId;
            model.Id = null; // Ensure it's a create operation

            var result = await _recipientConfigService.UpsertAsync(model);

            return CreatedAtAction(nameof(GetById), new { id = result.Data }, result);
        }

        [HttpPut("update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] RecipientConfigModel model)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            model.ActorId = actorId;
            model.Id = id; // Ensure it's an update operation

            var result = await _recipientConfigService.UpsertAsync(model);

            return Ok(result);
        }

        [HttpDelete("delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _recipientConfigService.DeleteAsync(id, actorId);

            return Ok(result);
        }

        [HttpPut("update-status/{id:int}")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _recipientConfigService.UpdateStatusAsync(id, request.IsActive, actorId);

            return Ok(result);
        }

        [HttpPut("set-as-base/{configId:int}")]
        public async Task<IActionResult> SetAsBaseConfig(int configId)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _recipientConfigService.SetAsBaseConfigAsync(configId, actorId);
            return Ok(result);
        }

        [HttpPost("clone/{sourceConfigId:int}")]
        public async Task<ActionResult<BaseResponse<RecipientConfigResponseModel>>> CloneConfig(int sourceConfigId, [FromBody] CloneConfigRequest request)
        {
            var actorId = HttpContext.GetUserId() ?? 0;
            var result = await _recipientConfigService.CloneConfigAsync(sourceConfigId, request.NewConfigName, actorId);

            return Ok(result);
        }

        [HttpGet("dropdown")]
        public async Task<IActionResult> GetForDropdown([FromQuery] string? configType = null)
        {
            var filter = new RecipientConfigFilterModel
            {
                ConfigType = configType,
                PageIndex = 1,
                PageSize = 1000 // Get all for dropdown
            };

            var result = await _recipientConfigService.GetAllAsync(filter);
            if (!result.Success || result.Data == null)
                return BadRequest(result);

            var dropdownData = result.Data.Select(rc => new
            {
                Value = rc.Id,
                Label = rc.ConfigName,
                Code = rc.ConfigCode,
                Type = rc.ConfigType,
                IsBase = rc.IsBase
            }).ToList();

            return Ok(new BaseResponse<object>
            {
                Success = true,
                Message = "Lấy danh sách cấu hình thành công",
                Data = dropdownData
            });
        }
    }

    /// <summary>
    /// Request model cho update status
    /// </summary>
    public class UpdateStatusRequest
    {
        public bool IsActive { get; set; }
    }

    /// <summary>
    /// Request model cho clone config
    /// </summary>
    public class CloneConfigRequest
    {
        public string NewConfigName { get; set; } = null!;
    }
}