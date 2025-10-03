using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Services.RecipientConfigs;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;
using Serilog;

namespace IrMailSystem.Api.Controllers.RecipientConfigs;

[ApiController]
[Route("api/imported-client")]
[AuthenActiveUser]
public class ImportedClientController : ControllerBase
{
    private readonly IImportedClientService _importedClientService;

    public ImportedClientController(IImportedClientService importedClientService, ILogger<ImportedClientController> logger)
    {
        _importedClientService = importedClientService;
        // keep ILogger in ctor for DI; use Serilog static Log for messages
    }

    #region Query Endpoints

    [HttpGet("paging")]
    public async Task<IActionResult> GetPaging([FromQuery] ImportedClientFilterModel filter)
    {
        var validationResult = ValidateRecipientConfigId(filter.RecipientConfigId);
        if (validationResult != null) return validationResult;

        Log.Information("Getting paged imported clients - ConfigId: {ConfigId}, Page: {Page}, Size: {Size}",
            filter.RecipientConfigId, filter.PageIndex, filter.PageSize);

        var result = await _importedClientService.GetPagingAsync(filter);
        return Ok(result);
    }

    [HttpGet("get/{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var validationResult = ValidateId(id);
        if (validationResult != null) return validationResult;

        Log.Information("Getting imported client by id: {Id}", id);
        var result = await _importedClientService.GetByIdAsync(id);

        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpGet("get-by-config/{recipientConfigId:int}")]
    public async Task<IActionResult> GetByConfigId(int recipientConfigId)
    {
        var validationResult = ValidateRecipientConfigId(recipientConfigId);
        if (validationResult != null) return validationResult;

        Log.Information("Getting imported clients by config id: {ConfigId}", recipientConfigId);
        var result = await _importedClientService.GetByConfigIdAsync(recipientConfigId);
        return Ok(result);
    }

    [HttpGet("find-duplicates/{recipientConfigId:int}")]
    public async Task<IActionResult> FindDuplicatesByEmail(int recipientConfigId)
    {
        var validationResult = ValidateRecipientConfigId(recipientConfigId);
        if (validationResult != null) return validationResult;

        Log.Information("Finding duplicate emails for config id: {ConfigId}", recipientConfigId);
        var result = await _importedClientService.FindDuplicatesByEmailAsync(recipientConfigId);
        return Ok(result);
    }

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] SearchImportedClientRequest request)
    {
        var validationResult = ValidateRequest(request) ?? ValidateRecipientConfigId(request.RecipientConfigId);
        if (validationResult != null) return validationResult;

        var result = await _importedClientService.SearchAsync(request);
        return Ok(result);
    }

    #endregion

    #region Command Endpoints

    [HttpPost("create")]
    public async Task<IActionResult> Create([FromBody] CreateImportedClientRequest request)
    {
        var validationResult = ValidateRequest(request);
        if (validationResult != null) return validationResult;
        var context = HttpContext;
        var userId = HttpContextUserExtensions.GetCurrentUser(context).UserId ?? 0;
        request.ActorId = userId;
        var result = await _importedClientService.CreateAsync(request);

        return result.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Data }, result)
            : BadRequest(result);
    }

    [HttpPut("update/{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateImportedClientRequest request)
    {
        var validationResult = ValidateRequest(request) ?? ValidateId(id);
        if (validationResult != null) return validationResult;
        var context = HttpContext;
        var userId = HttpContextUserExtensions.GetCurrentUser(context).UserId ?? 0;
        request.Id = id;
        request.ActorId = userId;
        var result = await _importedClientService.UpdateAsync(request);

        return HandleServiceResult(result);
    }

    [HttpDelete("delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var validationResult = ValidateId(id);
        if (validationResult != null) return validationResult;

        var context = HttpContext;
        var userId = HttpContextUserExtensions.GetCurrentUser(context).UserId ?? 0;
        var result = await _importedClientService.DeleteAsync(id, userId);
        return HandleServiceResult(result);
    }

    [HttpDelete("delete-by-config/{recipientConfigId:int}")]
    public async Task<IActionResult> DeleteByConfigId(int recipientConfigId)
    {
        var validationResult = ValidateRecipientConfigId(recipientConfigId);
        if (validationResult != null) return validationResult;
        var context = HttpContext;
        var userId = HttpContextUserExtensions.GetCurrentUser(context).UserId ?? 0;
        var result = await _importedClientService.DeleteByConfigIdAsync(recipientConfigId, userId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("bulk-delete")]
    public async Task<IActionResult> BulkDelete([FromBody] BulkDeleteImportedClientRequest request)
    {
        var validationResult = ValidateRequest(request) ??
                              ValidateBulkDeleteRequest(request) ??
                              ValidateRecipientConfigId(request.RecipientConfigId);
        if (validationResult != null) return validationResult;

        // ActorId is not a property of BulkDeleteImportedClientRequest; service will handle context if needed
        var result = await _importedClientService.BulkDeleteByEmailsAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("bulk-import")]
    public async Task<IActionResult> BulkImport([FromBody] BulkImportClientRequest request)
    {
        var validationResult = ValidateRequest(request) ??
                              ValidateBulkImportRequest(request) ??
                              ValidateRecipientConfigId(request.RecipientConfigId);
        if (validationResult != null) return validationResult;
        var context = HttpContext;
        var userId = HttpContextUserExtensions.GetCurrentUser(context).UserId ?? 0;

        request.ActorId = userId;
        Log.Information("Bulk importing {Count} clients for config {ConfigId}",
            request.Clients.Count, request.RecipientConfigId);

        var result = await _importedClientService.BulkImportAsync(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("validate-import-data")]
    public async Task<IActionResult> ValidateImportData([FromBody] ValidateImportDataRequest request)
    {
        var validationResult = ValidateRequest(request) ?? ValidateImportDataRequest(request);
        if (validationResult != null) return validationResult;
        var context = HttpContext;
        var userId = HttpContextUserExtensions.GetCurrentUser(context).UserId ?? 0;
        request.ActorId = userId;
        Log.Information("Validating {Count} import records", request.Data.Count);

        var result = await _importedClientService.ValidateImportDataAsync(request);
        return Ok(result);
    }

    #endregion

    #region Private Helper Methods


    private IActionResult? ValidateRequest<T>(T? request) where T : class
    {
        return request == null
            ? BadRequest(CreateErrorResponse<object>("Request không được để trống"))
            : null;
    }

    private IActionResult? ValidateId(int id)
    {
        return id <= 0
            ? BadRequest(CreateErrorResponse<object>("Id phải lớn hơn 0"))
            : null;
    }

    private IActionResult? ValidateRecipientConfigId(int recipientConfigId)
    {
        return recipientConfigId <= 0
            ? BadRequest(CreateErrorResponse<object>("RecipientConfigId là bắt buộc và phải lớn hơn 0"))
            : null;
    }

    private IActionResult? ValidateBulkDeleteRequest(BulkDeleteImportedClientRequest request)
    {
        return request.Ids?.Any() != true
            ? BadRequest(CreateErrorResponse<object>("Danh sách Id không được để trống"))
            : null;
    }

    private IActionResult? ValidateBulkImportRequest(BulkImportClientRequest request)
    {
        return request.Clients?.Any() != true
            ? BadRequest(CreateErrorResponse<object>("Danh sách client không được để trống"))
            : null;
    }

    private IActionResult? ValidateImportDataRequest(ValidateImportDataRequest request)
    {
        return request.Data?.Any() != true
            ? BadRequest(CreateErrorResponse<object>("Dữ liệu import không được để trống"))
            : null;
    }

    private IActionResult HandleServiceResult<T>(BaseResponse<T> result)
    {
        if (result.Success) return Ok(result);

        return result.Code switch
        {
            404 => NotFound(result),
            _ => BadRequest(result)
        };
    }

    private static BaseResponse<T> CreateErrorResponse<T>(string message)
    {
        return new BaseResponse<T>
        {
            Success = false,
            Message = message
        };
    }

    #endregion
}