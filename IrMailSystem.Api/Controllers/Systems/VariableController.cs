using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Systems;
using IrMailSystem.Shared.Services.Systems;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Shared.Constants.Roles;

namespace IrMailSystem.Api.Controllers.Systems
{
    [ApiController]
    [Route("api/variable")]
    [Produces("application/json")]
    public class VariableController : ControllerBase
    {
        private readonly IVariableService _service;
        public VariableController(IVariableService service)
        {
            _service = service;
        }

        /// <summary>
        /// Get a list of variables (only for Admin)
        /// </summary>
        [HttpPost("upsert")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<int>>> UpsertVariables([FromBody] VariableModel model)
        {
            model.ActorId = HttpContext.GetUserId();
            var result = await _service.UpsertAsync(model);
            return result;
        }

        /// <summary>
        /// Lấy toàn bộ biến chia theo scope (AdminOnly)
        /// </summary>
        [HttpGet("all")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<TPaging<VariableModel>>>> GetAllVariables([FromQuery] VariableFilterModel? model)
        {
            if (model == null || model.PageIndex < 0 || model.PageSize <= 0)
            {
                return await _service.GetAllAsync();
            }
            var result = await _service.GetPagingAsync(model);
            return result;

        }
    }
}
