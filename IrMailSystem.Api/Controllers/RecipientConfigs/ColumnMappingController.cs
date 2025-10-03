using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Services.RecipientConfigs;
using IrMailSystem.Api.Filters;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Shared.Constants.RecipentConfigs;
using Serilog;

namespace IrMailSystem.Api.Controllers.RecipientConfigs
{
    [ApiController]
    [Route("api/column-mapping")]
    [AuthenActiveUser]
    public class ColumnMappingController : ControllerBase
    {
        private readonly IColumnMappingService _columnMappingService;
        private readonly IFileProcessingService _fileProcessingService;

        public ColumnMappingController(
            IColumnMappingService columnMappingService,
            IFileProcessingService fileProcessingService,
            ILogger<ColumnMappingController> logger)
        {
            _columnMappingService = columnMappingService;
            _fileProcessingService = fileProcessingService;
            // keep ILogger in ctor for DI; use Serilog static Log for messages
        }

        /// <summary>
        /// Lấy column mapping configuration theo ID
        /// </summary>
        [HttpGet("{mappingId}")]
        public async Task<IActionResult> GetMappingById(int mappingId)
        {
            Log.Information("Getting column mapping by ID {MappingId}", mappingId);

            var result = await _columnMappingService.GetMappingByIdAsync(mappingId);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Tạo column mapping configuration mới
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateMapping([FromBody] CreateColumnMappingRequestModel request)
        {
            Log.Information("Creating new column mapping for RecipientConfig {RecipientConfigId}", request.RecipientConfigId);

            var result = await _columnMappingService.CreateMappingAsync(request, HttpContext.GetUserId());

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Cập nhật column mapping configuration
        /// </summary>
        [HttpPut("{mappingId}")]
        public async Task<IActionResult> UpdateMapping(int mappingId, [FromBody] CreateColumnMappingRequestModel request)
        {
            Log.Information("Updating column mapping {MappingId}", mappingId);

            var result = await _columnMappingService.UpdateMappingAsync(mappingId, request, HttpContext.GetUserId());

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Xóa column mapping configuration
        /// </summary>
        [HttpDelete("{mappingId}")]
        public async Task<IActionResult> DeleteMapping(int mappingId)
        {
            Log.Information("Deleting column mapping {MappingId}", mappingId);

            var result = await _columnMappingService.DeleteMappingAsync(mappingId, HttpContext.GetUserId());

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Đặt column mapping configuration làm mặc định
        /// </summary>
        [HttpPost("{mappingId}/set-default")]
        public async Task<IActionResult> SetAsDefaultMapping(int mappingId)
        {
            Log.Information("Setting column mapping {MappingId} as default", mappingId);

            var result = await _columnMappingService.SetAsDefaultMappingAsync(mappingId, HttpContext.GetUserId());

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Lấy danh sách các field có thể map
        /// </summary>
        [HttpGet("available-fields")]
        public async Task<IActionResult> GetAvailableFields()
        {
            Log.Information("Getting available fields for column mapping");

            var result = await _columnMappingService.GetAvailableFieldsAsync();

            return Ok(result);
        }

        /// <summary>
        /// Lấy tất cả column mapping (không phụ thuộc recipient config)
        /// </summary>
        [HttpGet("all")]
        public async Task<IActionResult> GetAllMappingsGlobal()
        {
            Log.Information("Getting all column mappings (global)");

            var result = await _columnMappingService.GetAllMappingsAsync();

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Lấy column mappings phân trang (global)
        /// </summary>
        [HttpGet("paging")]
        public async Task<IActionResult> GetMappingsPaged([FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 20, [FromQuery] string? q = null)
        {
            Log.Information("Getting paged column mappings PageIndex: {PageIndex}, PageSize: {PageSize}, Query: {Query}", pageIndex, pageSize, q);

            var result = await _columnMappingService.GetMappingsPagedAsync(pageIndex, pageSize, q);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Auto-detect column mapping từ file headers
        /// </summary>
        [HttpPost("auto-detect")]
        public async Task<IActionResult> AutoDetectMapping([FromBody] AutoDetectMappingRequestModel request)
        {
            Log.Information("Auto-detecting column mapping for {Count} headers", request.FileHeaders.Count);

            var result = await _columnMappingService.AutoDetectMappingAsync(request);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Auto-detect column mapping từ uploaded file
        /// </summary>
        [HttpPost("auto-detect-from-file")]
        public async Task<IActionResult> AutoDetectMappingFromFile(IFormFile file, [FromForm] ImportFileType fileType)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new BaseResponse<AutoDetectMappingResponseModel>
                {
                    Success = false,
                    Message = "File không được để trống"
                });
            }

            Log.Information("Auto-detecting column mapping from file: {FileName}, Type: {FileType}",
                file.FileName, fileType);

            using var stream = file.OpenReadStream();
            var result = await _fileProcessingService.AutoDetectMappingFromFileAsync(stream, fileType);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Lấy file headers từ uploaded file
        /// </summary>
        [HttpPost("get-file-headers")]
        public async Task<IActionResult> GetFileHeaders(IFormFile file, [FromForm] ImportFileType fileType)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new BaseResponse<List<string>>
                {
                    Success = false,
                    Message = "File không được để trống"
                });
            }

            Log.Information("Getting file headers from: {FileName}, Type: {FileType}",
                file.FileName, fileType);

            using var stream = file.OpenReadStream();
            var result = await _fileProcessingService.GetFileHeadersAsync(stream, fileType);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        /// <summary>
        /// Process file với custom column mapping
        /// </summary>
        [HttpPost("process-file-with-mapping")]
        public async Task<IActionResult> ProcessFileWithMapping(
            IFormFile file,
            [FromForm] ImportFileType fileType,
            [FromForm] string? mappingsJson = null,
            [FromForm] int? recipientConfigId = null)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new BaseResponse<List<ImportClientData>>
                {
                    Success = false,
                    Message = "File không được để trống"
                });
            }

            Log.Information("Processing file with custom mapping: {FileName}, Type: {FileType}",
                file.FileName, fileType);

            try
            {
                List<ColumnMappingItemModel> mappings;

                if (!string.IsNullOrEmpty(mappingsJson))
                {
                    var options = new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    };

                    mappings = System.Text.Json.JsonSerializer.Deserialize<List<ColumnMappingItemModel>>(mappingsJson, options)
                               ?? new List<ColumnMappingItemModel>();
                }
                else
                {
                    // Use default mapping if no custom mapping provided
                    mappings = _columnMappingService.GetDefaultMapping();
                }

                using var stream = file.OpenReadStream();
                var result = await _fileProcessingService.ProcessImportFileWithMappingAsync(
                    stream, fileType, mappings, recipientConfigId, HttpContext.GetUserId());

                if (!result.Success)
                    return BadRequest(result);

                return Ok(result);
            }
            catch (System.Text.Json.JsonException)
            {
                return BadRequest(new BaseResponse<List<ImportClientData>>
                {
                    Success = false,
                    Message = "Định dạng JSON mapping không hợp lệ"
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error processing file with custom mapping");
                return BadRequest(new BaseResponse<List<ImportClientData>>
                {
                    Success = false,
                    Message = "Lỗi khi xử lý file với custom mapping"
                });
            }
        }
    }
}