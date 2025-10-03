using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Services.RecipientConfigs;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;
using Serilog;

namespace IrMailSystem.Api.Controllers.RecipientConfigs;

[ApiController]
[Route("api/client-group-config")]
[AuthenActiveUser]
public class ClientGroupConfigController : ControllerBase
{
    #region Fields

    private readonly IClientGroupConfigService _clientGroupConfigService;

    #endregion

    #region Constructor

    public ClientGroupConfigController(IClientGroupConfigService clientGroupConfigService, ILogger<ClientGroupConfigController> logger)
    {
        _clientGroupConfigService = clientGroupConfigService;
        // keep ILogger for DI; use Serilog static Log for messages
    }

    #endregion

    #region Query Endpoints

    [HttpGet("paging")]
    public async Task<IActionResult> GetPaging([FromQuery] ClientGroupConfigFilterModel filter)
    {
        Log.Information("Getting paged client group configs - ConfigId: {ConfigId}, Page: {Page}, Size: {Size}",
            filter.RecipientConfigId, filter.PageIndex, filter.PageSize);

        var result = await _clientGroupConfigService.GetPagingAsync(filter);
        return Ok(result);
    }

    [HttpGet("get/{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var validationResult = ValidateId(id);
        if (validationResult != null) return validationResult;

        Log.Information("Getting client group config by id: {Id}", id);
        var result = await _clientGroupConfigService.GetByIdAsync(id);

        return HandleServiceResult(result, notFoundOnFailure: true);
    }

    [HttpGet("get-by-config/{recipientConfigId:int}")]
    public async Task<IActionResult> GetByConfigId(int recipientConfigId)
    {
        var validationResult = ValidateRecipientConfigId(recipientConfigId);
        if (validationResult != null) return validationResult;

        Log.Information("Getting client group configs by config id: {ConfigId}", recipientConfigId);
        var result = await _clientGroupConfigService.GetByConfigIdAsync(recipientConfigId);

        return Ok(result);
    }

    [HttpGet("check-group-exists")]
    public async Task<IActionResult> IsGroupExistsInConfig([FromQuery] int groupId, [FromQuery] int recipientConfigId)
    {
        var validationResult = ValidateId(groupId, "GroupId") ?? ValidateRecipientConfigId(recipientConfigId);
        if (validationResult != null) return validationResult;

        Log.Information("Checking if group exists: {GroupId} in config {ConfigId}", groupId, recipientConfigId);
        var result = await _clientGroupConfigService.IsGroupExistsInConfigAsync(groupId, recipientConfigId);

        return Ok(result);
    }

    #endregion

    #region Command Endpoints

    /// <summary>
    /// Tạo mới hoặc cập nhật client group config - kiểm tra Id để quyết định create hay update
    /// </summary>
    [HttpPost("upsert")]
    public async Task<IActionResult> Upsert([FromBody] ClientGroupConfigModel model)
    {
        var validationResult = ValidateRequest(model);
        if (validationResult != null) return validationResult;

        var actorId = HttpContext.GetUserId() ?? 0;
        model.ActorId = actorId;

        var result = await _clientGroupConfigService.UpsertAsync(model);

        return HandleServiceResult(result,
            successStatusCode: 201,
            createdAction: nameof(GetById),
            routeValues: new { id = result.Data });
    }

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] ClientGroupConfigModel model)
    {
        var validationResult = ValidateRequest(model);
        if (validationResult != null) return validationResult;

        var actorId = HttpContext.GetUserId() ?? 0;
        model.ActorId = actorId;
        model.Id = null; // Ensure it's a create operation

        var result = await _clientGroupConfigService.UpsertAsync(model);

        return HandleServiceResult(result,
            successStatusCode: 201,
            createdAction: nameof(GetById),
            routeValues: new { id = result.Data });
    }

    [HttpPut("update/{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ClientGroupConfigModel model)
    {
        var validationResult = ValidateId(id) ?? ValidateRequest(model);
        if (validationResult != null) return validationResult;

        var actorId = HttpContext.GetUserId() ?? 0;
        model.ActorId = actorId;
        model.Id = id; // Ensure it's an update operation

        var result = await _clientGroupConfigService.UpsertAsync(model);

        return HandleServiceResult(result, notFoundOnFailure: true);
    }

    [HttpDelete("delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var validationResult = ValidateId(id);
        if (validationResult != null) return validationResult;

        var actorId = HttpContext.GetUserId() ?? 0;
        var result = await _clientGroupConfigService.DeleteAsync(id, actorId);

        return HandleServiceResult(result, notFoundOnFailure: true);
    }

    [HttpDelete("bulk-delete")]
    public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteRequest request)
    {
        var validationResult = ValidateBulkDeleteRequest(request);
        if (validationResult != null) return validationResult;

        var actorId = HttpContext.GetUserId() ?? 0;
        var result = await _clientGroupConfigService.BulkDeleteAsync(request.Ids, actorId);

        return HandleServiceResult(result);
    }

    [HttpPost("bulk-create")]
    public async Task<IActionResult> BulkCreate([FromBody] BulkCreateClientGroupConfigRequest request)
    {
        var validationResult = ValidateBulkCreateRequest(request);
        if (validationResult != null) return validationResult;

        var actorId = HttpContext.GetUserId() ?? 0;
        request.ActorId = actorId;

        Log.Information("Bulk creating {Count} client group configs for config {ConfigId}",
            request.GroupIds?.Count ?? 0, request.RecipientConfigId);

        var result = await _clientGroupConfigService.BulkCreateAsync(request);

        return HandleServiceResult(result);
    }

    #endregion

    #region Private Helper Methods

    private IActionResult? ValidateRequest(ClientGroupConfigModel model)
    {
        if (model == null)
            return BadRequest(new BaseResponse<object> { Success = false, Message = "Model không được để trống" });

        if (model.RecipientConfigId <= 0)
            return BadRequest(new BaseResponse<object> { Success = false, Message = "RecipientConfigId không hợp lệ" });

        if (model.GroupId <= 0)
            return BadRequest(new BaseResponse<object> { Success = false, Message = "GroupId không hợp lệ" });

        return null;
    }

    private IActionResult? ValidateId(int id, string fieldName = "Id")
    {
        if (id <= 0)
            return BadRequest(new BaseResponse<object> { Success = false, Message = $"{fieldName} không hợp lệ" });

        return null;
    }

    private IActionResult? ValidateRecipientConfigId(int recipientConfigId)
    {
        return ValidateId(recipientConfigId, "RecipientConfigId");
    }

    private IActionResult? ValidateBulkDeleteRequest(BulkDeleteRequest request)
    {
        if (request?.Ids == null || !request.Ids.Any())
            return BadRequest(new BaseResponse<object> { Success = false, Message = "Danh sách Id không được để trống" });

        if (request.Ids.Any(id => id <= 0))
            return BadRequest(new BaseResponse<object> { Success = false, Message = "Tất cả Id phải lớn hơn 0" });

        return null;
    }

    private IActionResult? ValidateBulkCreateRequest(BulkCreateClientGroupConfigRequest request)
    {
        if (request == null)
            return BadRequest(new BaseResponse<object> { Success = false, Message = "Request không được để trống" });

        if (request.RecipientConfigId <= 0)
            return BadRequest(new BaseResponse<object> { Success = false, Message = "RecipientConfigId không hợp lệ" });

        if (request.GroupIds == null || !request.GroupIds.Any())
            return BadRequest(new BaseResponse<object> { Success = false, Message = "Danh sách GroupId không được để trống" });

        if (request.GroupIds.Any(id => id <= 0))
            return BadRequest(new BaseResponse<object> { Success = false, Message = "Tất cả GroupId phải lớn hơn 0" });

        return null;
    }

    private IActionResult HandleServiceResult<T>(BaseResponse<T> result,
        bool notFoundOnFailure = false,
        int successStatusCode = 200,
        string? createdAction = null,
        object? routeValues = null)
    {
        if (!result.Success)
        {
            return result.Code switch
            {
                404 when notFoundOnFailure => NotFound(result),
                _ => BadRequest(result)
            };
        }

        return successStatusCode switch
        {
            201 when createdAction != null => CreatedAtAction(createdAction, routeValues, result),
            _ => Ok(result)
        };
    }

    #endregion
}