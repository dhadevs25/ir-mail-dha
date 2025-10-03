using System.ComponentModel.DataAnnotations;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Systems;
using IrMailSystem.Shared.Services.Systems;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Constants.Roles;

namespace IrMailSystem.Api.Controllers.Systems
{
    [ApiController]
    [Route("api/smtp-config")]
    [Produces("application/json")]
    public class SmtpConfigController : ControllerBase
    {
        private readonly ISmtpConfigService _service;
        public SmtpConfigController(ISmtpConfigService service)
        {
            _service = service;
        }

        /// <summary>
        /// Add a new SMTP configuration (AdminOnly)
        /// </summary>
        [HttpPost]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<int>>> Add([FromBody][Required] SmtpConfigModel model)
        {
            model.ActorId = HttpContext.GetUserId();
            var result = await _service.UpsertAsync(model);
            return result;
        }

        /// <summary>
        /// Update an existing SMTP configuration (AdminOnly)
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<int>>> Update(int id, [FromBody][Required] SmtpConfigModel model)
        {
            model.Id = id; // Set ID from route
            model.ActorId = HttpContext.GetUserId();
            var result = await _service.UpsertAsync(model);
            return result;
        }

        /// <summary>
        /// Delete an SMTP configuration (AdminOnly)
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<bool>>> Delete(int id)
        {
            var actorId = HttpContext.GetUserId();
            var result = await _service.DeleteAsync(id, actorId!.Value);
            return result;
        }

        /// <summary>
        /// Get details of an SMTP configuration (AdminOnly)
        /// </summary>
        [HttpGet("{id}")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<SmtpConfigResponse>>> GetDetail(int id)
        {
            var result = await _service.GetByIdAsync(id);
            return result;
        }

        /// <summary>
        /// Get a list of SMTP configurations (AdminOnly)
        /// </summary>
        [HttpGet("paging")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<TPaging<SmtpConfigResponse>>>> GetList([FromQuery] SmtpConfigFilterModel model)
        {
            var result = await _service.GetAllAsync(model);
            return result;
        }

        /// <summary>
        /// Get active SMTP configuration (CanEdit)
        /// </summary>
        [HttpGet("active")]
        [Authorize(Roles = RoleGroups.CanEdit)]
        public async Task<ActionResult<BaseResponse<SmtpConfigModel>>> GetActiveConfig()
        {
            var result = await _service.GetActiveConfigAsync();
            return result;
        }

        /// <summary>
        /// Test SMTP connection by configId (AdminOnly)
        /// </summary>
        [HttpPost("test-connection/{configId}")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<SmtpConfigConnectionResult>>> TestConnection(int configId)
        {
            var result = await _service.TestConnectionAsync(configId);
            return result;
        }

        /// <summary>
        /// Test SMTP connection with configuration model (AdminOnly)
        /// </summary>
        [HttpPost("test-connection")]
        [Authorize(Roles = RoleGroups.AdminOnly)]
        public async Task<ActionResult<BaseResponse<SmtpConfigConnectionResult>>> TestConnection([FromBody][Required] SmtpConfigModel model)
        {
            var result = await _service.TestConnectionAsync(model);
            return result;
        }

        /// <summary>
        /// Test sending email using specific SMTP configuration (AdminOnly)
        /// </summary>
        [HttpPost("test-send-email/{configId}")]
        [Authorize(Roles = RoleGroups.CanEdit)]
        public async Task<ActionResult<BaseResponse<bool>>> TestSendEmail(int configId, [FromBody][Required] SmtpTestEmailModel model)
        {
            var result = await _service.SendTestEmailAsync(configId, model);
            return result;
        }

        /// <summary>
        /// Test sending email using active SMTP configurations (CanEdit)
        /// </summary>
        [HttpPost("test-send-email")]
        [Authorize(Roles = RoleGroups.CanEdit)]
        public async Task<ActionResult<BaseResponse<bool>>> TestSendEmail([FromBody][Required] SmtpTestEmailModel model)
        {
            var result = await _service.SendTestEmailAsync(model);
            return result;
        }
    }
}
