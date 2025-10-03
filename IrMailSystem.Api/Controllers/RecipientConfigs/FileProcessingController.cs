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
    [Route("api/file-processing")]
    [AuthenActiveUser]
    public class FileProcessingController : ControllerBase
    {
        private readonly IFileProcessingService _fileProcessingService;

        public FileProcessingController(IFileProcessingService fileProcessingService, ILogger<FileProcessingController> logger)
        {
            _fileProcessingService = fileProcessingService;
            // keep ILogger in ctor for DI; use Serilog static Log for messages
        }

        [HttpPost("process-import-file")]
        public async Task<IActionResult> ProcessImportFile(IFormFile file, [FromForm] ImportFileType fileType, [FromForm] int? recipientConfigId = null)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new BaseResponse<List<ImportClientData>>
                {
                    Success = false,
                    Message = "File không được để trống"
                });
            }

            Log.Information("Processing import file: {FileName}, Type: {FileType}, RecipientConfigId: {RecipientConfigId}",
                file.FileName, fileType, recipientConfigId);

            using var stream = file.OpenReadStream();

            BaseResponse<List<ImportClientData>> result;

            if (recipientConfigId.HasValue)
            {
                // Process and save to database
                result = await _fileProcessingService.ProcessImportFileAsync(stream, fileType, recipientConfigId.Value, HttpContext.GetUserId());
            }
            else
            {
                // Just process without saving
                result = await _fileProcessingService.ProcessImportFileAsync(stream, fileType);
            }

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("generate-export-file")]
        public async Task<IActionResult> GenerateExportFile([FromBody] GenerateExportFileRequest request)
        {
            Log.Information("Generating export file for {Count} clients, Type: {FileType}",
                request.Clients?.Count ?? 0, request.FileType);

            var clients = request.Clients ?? new List<ExportClientData>();
            var result = await _fileProcessingService.GenerateExportFileAsync(clients, request.FileType);

            if (!result.Success)
                return BadRequest(result);

            var fileName = GetExportFileName(request.FileType);
            var contentType = GetContentType(request.FileType);

            return File(result.Data!, contentType, fileName);
        }

        [HttpPost("validate-import-file")]
        public async Task<IActionResult> ValidateImportFile(IFormFile file, [FromForm] ImportFileType fileType)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new BaseResponse<bool>
                {
                    Success = false,
                    Message = "File không được để trống"
                });
            }

            Log.Information("Validating import file: {FileName}, Type: {FileType}", file.FileName, fileType);

            using var stream = file.OpenReadStream();
            var result = await _fileProcessingService.ValidateImportFileAsync(stream, fileType);

            return Ok(result);
        }

        [HttpGet("generate-import-template")]
        public async Task<IActionResult> GenerateImportTemplate([FromQuery] ExportFileType fileType = ExportFileType.CSV)
        {
            Log.Information("Generating import template, Type: {FileType}", fileType);

            var result = await _fileProcessingService.GenerateImportTemplateAsync(fileType);

            if (!result.Success)
                return BadRequest(result);

            var fileName = GetTemplateFileName(fileType);
            var contentType = GetContentType(fileType);

            return File(result.Data!, contentType, fileName);
        }

        [HttpGet("import-instructions")]
        public async Task<IActionResult> GetImportInstructions()
        {
            Log.Information("Getting import instructions");

            var result = await _fileProcessingService.GetImportInstructionsAsync();
            if (!result.Success || string.IsNullOrEmpty(result.Data))
                return BadRequest(result);

            var fileName = "import_instructions.txt";
            var contentType = "text/plain; charset=utf-8";
            var fileBytes = System.Text.Encoding.UTF8.GetBytes(result.Data);
            return File(fileBytes, contentType, fileName);
        }

        #region Private Methods

        private static string GetExportFileName(ExportFileType fileType)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            return fileType switch
            {
                ExportFileType.CSV => $"exported_clients_{timestamp}.csv",
                ExportFileType.Excel => $"exported_clients_{timestamp}.xlsx",
                _ => $"exported_clients_{timestamp}.csv"
            };
        }

        private static string GetTemplateFileName(ExportFileType fileType)
        {
            return fileType switch
            {
                ExportFileType.CSV => "import_template.csv",
                ExportFileType.Excel => "import_template.xlsx",
                _ => "import_template.csv"
            };
        }

        private static string GetContentType(ExportFileType fileType)
        {
            return fileType switch
            {
                ExportFileType.CSV => "text/csv",
                ExportFileType.Excel => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                _ => "text/csv"
            };
        }

        #endregion
    }

    /// <summary>
    /// Request model cho generate export file
    /// </summary>
    public class GenerateExportFileRequest
    {
        public List<ExportClientData> Clients { get; set; } = new List<ExportClientData>();
        public ExportFileType FileType { get; set; } = ExportFileType.CSV;
    }
}