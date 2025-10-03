using IrMailSystem.Shared.Constants.RecipentConfigs;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using AutoMapper;
using System.Text;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Services.RecipientConfigs.Helpers;
using IrMailSystem.Shared.Helpers;
using OfficeOpenXml;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;

namespace IrMailSystem.Shared.Services.RecipientConfigs
{
    public interface IFileProcessingService
    {
        Task<BaseResponse<List<ImportClientData>>> ProcessImportFileAsync(Stream fileStream, ImportFileType fileType);
        Task<BaseResponse<List<ImportClientData>>> ProcessImportFileAsync(Stream fileStream, ImportFileType fileType, int recipientConfigId, int? actorId = null);
        Task<BaseResponse<List<ImportClientData>>> ProcessImportFileWithMappingAsync(Stream fileStream, ImportFileType fileType, List<ColumnMappingItemModel> mappings, int? recipientConfigId = null, int? actorId = null);
        Task<BaseResponse<byte[]>> GenerateExportFileAsync(List<ExportClientData> clients, ExportFileType fileType);
        Task<BaseResponse<bool>> ValidateImportFileAsync(Stream fileStream, ImportFileType fileType);
        Task<BaseResponse<byte[]>> GenerateImportTemplateAsync(ExportFileType fileType);
        Task<BaseResponse<string>> GetImportInstructionsAsync();
        Task<BaseResponse<List<string>>> GetFileHeadersAsync(Stream fileStream, ImportFileType fileType);
        Task<BaseResponse<AutoDetectMappingResponseModel>> AutoDetectMappingFromFileAsync(Stream fileStream, ImportFileType fileType);
    }

    public class FileProcessingService : IFileProcessingService
    {
        private readonly IImportedClientRepository _importedClientRepository;
        private readonly IRecipientConfigRepository _configRepository;
        private readonly IMapper _mapper;
        private readonly IColumnMappingService _columnMappingService;

        public FileProcessingService(
            IImportedClientRepository importedClientRepository,
            IRecipientConfigRepository configRepository,
            IMapper mapper,
            IColumnMappingService columnMappingService)
        {
            _importedClientRepository = importedClientRepository;
            _configRepository = configRepository;
            _mapper = mapper;
            _columnMappingService = columnMappingService;
        }

        public async Task<BaseResponse<List<ImportClientData>>> ProcessImportFileAsync(Stream fileStream, ImportFileType fileType)
        {
            return await ProcessFileByTypeAsync(fileStream, fileType, ProcessCsvFileAsync, ProcessExcelFileAsync);
        }

        public async Task<BaseResponse<List<ImportClientData>>> ProcessImportFileAsync(Stream fileStream, ImportFileType fileType, int recipientConfigId, int? actorId = null)
        {
            if (!await _configRepository.ExistsAsync(recipientConfigId))
                throw new NotFoundException("RecipientConfig không tồn tại");

            // Process file first
            var processResult = await ProcessFileByTypeAsync(fileStream, fileType, ProcessCsvFileAsync, ProcessExcelFileAsync);
            if (!processResult.Success || processResult.Data == null)
                return processResult;

            var importData = processResult.Data;

            // Save to database if data exists
            if (importData.Any())
            {
                var savedEntities = await SaveImportDataToDatabase(importData, recipientConfigId, actorId);
                SharedSerilog.Information($"Saved {savedEntities.Count} records to database");
            }

            SharedSerilog.Information($"Processed and saved import file with {importData.Count} records");
            return Helper.CreateSuccessResponse(importData, $"Xử lý và lưu thành công {importData.Count} bản ghi");
        }

        public async Task<BaseResponse<bool>> ValidateImportFileAsync(Stream fileStream, ImportFileType fileType)
        {
            var valid = fileType switch
            {
                ImportFileType.CSV => await ValidateCsvFileAsync(fileStream),
                ImportFileType.Excel => await ValidateExcelFileAsync(fileStream),
                _ => throw new DomainValidationException("Loại file không được hỗ trợ")
            };

            return Helper.CreateSuccessResponse(valid);
        }

        public async Task<BaseResponse<byte[]>> GenerateExportFileAsync(List<ExportClientData> clients, ExportFileType fileType)
        {
            var file = fileType switch
            {
                ExportFileType.CSV => await GenerateCsvFileAsync(clients),
                ExportFileType.Excel => await GenerateExcelFileAsync(clients),
                _ => throw new DomainValidationException("Loại file không được hỗ trợ")
            };

            return Helper.CreateSuccessResponse(file);
        }

        public async Task<BaseResponse<byte[]>> GenerateImportTemplateAsync(ExportFileType fileType)
        {
            var templateData = ImportValidationHelper.CreateTemplateData();
            var templateFile = fileType switch
            {
                ExportFileType.CSV => await GenerateCsvFileAsync(templateData),
                ExportFileType.Excel => await GenerateExcelFileAsync(templateData),
                _ => throw new DomainValidationException("Loại file không được hỗ trợ")
            };

            return Helper.CreateSuccessResponse(templateFile, "Tạo template thành công");
        }

        public async Task<BaseResponse<string>> GetImportInstructionsAsync()
        {
            await Task.CompletedTask;
            var instructions = ImportValidationHelper.BuildImportInstructions();
            return Helper.CreateSuccessResponse(instructions);
        }

        public async Task<BaseResponse<List<ImportClientData>>> ProcessImportFileWithMappingAsync(
            Stream fileStream, ImportFileType fileType, List<ColumnMappingItemModel> mappings,
            int? recipientConfigId = null, int? actorId = null)
        {
            try
            {
                var importData = fileType switch
                {
                    ImportFileType.CSV => await ProcessCsvFileWithMappingAsync(fileStream, mappings),
                    ImportFileType.Excel => await ProcessExcelFileWithMappingAsync(fileStream, mappings),
                    _ => throw new FileHandleException("Loại file không được hỗ trợ")
                };

                // Save to database if recipientConfigId is provided
                if (recipientConfigId.HasValue && importData.Any())
                {
                    var savedEntities = await SaveImportDataToDatabase(importData, recipientConfigId.Value, actorId);
                    SharedSerilog.Information("Saved {Count} records to database", savedEntities.Count);
                }

                SharedSerilog.Information("Processed import file with mapping, {Count} records", importData.Count);
                return Helper.CreateSuccessResponse(importData, $"Xử lý thành công {importData.Count} bản ghi với column mapping");
            }
            catch (NotSupportedException)
            {
                // Unsupported file -> surface as file handling error
                throw new FileHandleException("Loại file không được hỗ trợ");
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error processing import file with mapping");
                // Wrap unexpected exceptions as FileHandleException so middleware maps correctly
                throw new FileHandleException("Lỗi khi xử lý file import với column mapping", ex);
            }
        }

        public async Task<BaseResponse<List<string>>> GetFileHeadersAsync(Stream fileStream, ImportFileType fileType)
        {
            try
            {
                var headers = fileType switch
                {
                    ImportFileType.CSV => await GetCsvHeadersAsync(fileStream),
                    ImportFileType.Excel => await GetExcelHeadersAsync(fileStream),
                    _ => throw new NotSupportedException("Loại file không được hỗ trợ")
                };

                return Helper.CreateSuccessResponse(headers);
            }
            catch (NotSupportedException)
            {
                throw new FileHandleException("Loại file không được hỗ trợ");
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error getting file headers");
                throw new FileHandleException("Lỗi khi đọc header file");
            }
        }

        public async Task<BaseResponse<AutoDetectMappingResponseModel>> AutoDetectMappingFromFileAsync(Stream fileStream, ImportFileType fileType)
        {
            try
            {
                // Get file headers first
                var headersResult = await GetFileHeadersAsync(fileStream, fileType);
                if (!headersResult.Success || headersResult.Data == null)
                    throw new FileHandleException("Không thể đọc headers từ file");

                // Auto-detect mapping using column mapping service
                var autoDetectRequest = new AutoDetectMappingRequestModel
                {
                    FileHeaders = headersResult.Data
                };

                return await _columnMappingService.AutoDetectMappingAsync(autoDetectRequest);
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error auto-detecting mapping from file");
                throw new FileHandleException("Error auto-detecting mapping from file", ex);
            }
        }

        #region Private Methods

        private async Task<List<ImportClientData>> ProcessCsvFileAsync(Stream fileStream)
        {
            var importData = new List<ImportClientData>();
            using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                BadDataFound = null,
                MissingFieldFound = null,
                HeaderValidated = null,
                IgnoreBlankLines = true,
                TrimOptions = TrimOptions.Trim,
            };
            using var csv = new CsvReader(reader, config);
            if (!await csv.ReadAsync() || !csv.ReadHeader())
                throw new FileHandleException("File CSV rỗng hoặc không có header");

            var headers = csv.HeaderRecord;
            if (headers == null || !headers.Any(h => h.Equals("Email", StringComparison.OrdinalIgnoreCase)))
                throw new FileHandleException("File CSV phải có cột Email");

            while (await csv.ReadAsync())
            {
                try
                {
                    var clientData = new ImportClientData();
                    foreach (var header in headers)
                    {
                        var value = csv.GetField(header);
                        switch (header.ToLower())
                        {
                            case "email":
                                clientData.Email = value ?? "";
                                break;
                            case "username":
                                clientData.UserName = value;
                                break;
                            case "phonenumber":
                            case "phone":
                                clientData.PhoneNumber = value;
                                break;
                            case "address":
                                clientData.Address = value;
                                break;
                            case "fullname":
                            case "name":
                                clientData.FullName = value;
                                break;
                            case "firstname":
                                clientData.FirstName = value;
                                break;
                            case "lastname":
                                clientData.LastName = value;
                                break;
                            case "middlename":
                                clientData.MiddleName = value;
                                break;
                            case "birthday":
                                if (!string.IsNullOrWhiteSpace(value) && DateTime.TryParse(value, out var birthday))
                                {
                                    clientData.Birthday = ((DateTimeOffset)birthday).ToUnixTimeSeconds();
                                }
                                break;
                            case "clientid":
                                clientData.UserName = value;
                                break;
                            case "groupid":
                                break;
                            case "department":
                                clientData.Address = value;
                                break;
                        }
                    }
                    clientData.RawData = string.Join(",", headers.Select(h => csv.GetField(h)));
                    importData.Add(clientData);
                }
                catch (Exception ex)
                {
                    SharedSerilog.Warning("Error processing csv line: {Error}", ex.Message);
                }
            }
            return importData;
        }

        private async Task<List<ImportClientData>> ProcessExcelFileAsync(Stream fileStream)
        {
            await Task.Yield();

            var importData = new List<ImportClientData>();
            using var package = new ExcelPackage(fileStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
                return importData;

            var colCount = worksheet.Dimension.End.Column;
            var rowCount = worksheet.Dimension.End.Row;
            var headers = new List<string>();
            for (int col = 1; col <= colCount; col++)
            {
                headers.Add(worksheet.Cells[1, col].Text?.Trim() ?? string.Empty);
            }
            if (!headers.Any(h => h.Equals("Email", StringComparison.OrdinalIgnoreCase)))
                throw new FileHandleException("File Excel phải có cột Email");

            for (int row = 2; row <= rowCount; row++)
            {
                try
                {
                    var clientData = new ImportClientData();
                    for (int col = 1; col <= colCount; col++)
                    {
                        var header = headers[col - 1];
                        var value = worksheet.Cells[row, col].Text?.Trim();
                        switch (header.ToLower())
                        {
                            case "email":
                                clientData.Email = value ?? "";
                                break;
                            case "username":
                                clientData.UserName = value;
                                break;
                            case "phonenumber":
                            case "phone":
                                clientData.PhoneNumber = value;
                                break;
                            case "address":
                                clientData.Address = value;
                                break;
                            case "fullname":
                            case "name":
                                clientData.FullName = value;
                                break;
                            case "firstname":
                                clientData.FirstName = value;
                                break;
                            case "lastname":
                                clientData.LastName = value;
                                break;
                            case "middlename":
                                clientData.MiddleName = value;
                                break;
                            case "birthday":
                                if (!string.IsNullOrWhiteSpace(value) && DateTime.TryParse(value, out var birthday))
                                {
                                    clientData.Birthday = ((DateTimeOffset)birthday).ToUnixTimeSeconds();
                                }
                                break;
                            case "clientid":
                                clientData.UserName = value;
                                break;
                            case "groupid":
                                break;
                            case "department":
                                clientData.Address = value;
                                break;
                        }
                    }
                    clientData.RawData = string.Join(",", headers.Select((h, i) => worksheet.Cells[row, i + 1].Text));
                    importData.Add(clientData);
                }
                catch (Exception ex)
                {
                    SharedSerilog.Warning("Error processing excel row {Row}: {Error}", row, ex.Message);
                }
            }
            return importData;
        }

        private async Task<byte[]> GenerateCsvFileAsync(List<ExportClientData> clients)
        {
            var csv = new StringBuilder();

            // Header
            csv.AppendLine("Email,UserName,PhoneNumber,Address,FullName,FirstName,LastName,MiddleName,Birthday,Phone,CreatedAt");

            // Data rows
            foreach (var client in clients)
            {
                csv.AppendLine($"\"{client.Email}\",\"{client.UserName}\",\"{client.PhoneNumber}\",\"{client.Address}\",\"{client.FullName}\",\"{client.FirstName}\",\"{client.LastName}\",\"{client.MiddleName}\",\"{client.Birthday}\",\"{client.Phone}\",\"{client.CreatedAt:yyyy-MM-dd HH:mm:ss}\"");
            }

            await Task.CompletedTask;
            return Encoding.UTF8.GetBytes(csv.ToString());
        }

        private async Task<byte[]> GenerateExcelFileAsync(List<ExportClientData> clients)
        {
            // Đây sẽ là implementation để tạo Excel file
            // Cần thêm thư viện như EPPlus hoặc NPOI
            // Tạm thời return empty byte array
            await Task.CompletedTask;

            SharedSerilog.Warning("Excel generation not implemented yet");
            return Array.Empty<byte>();
        }

        private async Task<bool> ValidateCsvFileAsync(Stream fileStream)
        {
            try
            {
                using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                var headerLine = await reader.ReadLineAsync();

                if (string.IsNullOrEmpty(headerLine))
                    return false;

                var headers = headerLine.Split(',').Select(h => h.Trim().Trim('"')).ToArray();

                // Kiểm tra có cột Email không
                return headers.Any(h => h.Equals("Email", StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> ValidateExcelFileAsync(Stream fileStream)
        {
            // Tạm thời return true, cần implement Excel validation
            await Task.CompletedTask;
            return true;
        }

        private async Task<List<ImportedClient>> SaveImportDataToDatabase(List<ImportClientData> importData, int recipientConfigId, int? actorId)
        {
            try
            {
                var entities = new List<ImportedClient>();

                foreach (var item in importData)
                {
                    // Validate email format nếu cần
                    if (string.IsNullOrEmpty(item.Email) || !ImportValidationHelper.IsValidEmail(item.Email))
                    {
                        SharedSerilog.Warning("Skipping invalid email: {Email}", item.Email);
                        continue;
                    }

                    var entity = new ImportedClient
                    {
                        RecipientConfigId = recipientConfigId,
                        Email = item.Email,
                        UserName = item.UserName,
                        PhoneNumber = item.PhoneNumber,
                        Address = item.Address,
                        FullName = item.FullName,
                        FirstName = item.FirstName,
                        LastName = item.LastName,
                        MiddleName = item.MiddleName,
                        Birthday = item.Birthday,
                        Phone = item.Phone,
                        RawData = item.RawData,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = actorId
                    };

                    entities.Add(entity);
                }

                if (entities.Any())
                {
                    await _importedClientRepository.AddRangeAsync(entities);
                    await _importedClientRepository.SaveChangesAsync();
                }

                return entities;
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error saving import data to database");
                throw new DatabaseException("Lỗi khi lưu dữ liệu import vào database", ex);
            }
        }



        private async Task<List<ImportClientData>> ProcessCsvFileWithMappingAsync(Stream fileStream, List<ColumnMappingItemModel> mappings)
        {
            var importData = new List<ImportClientData>();
            using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                BadDataFound = null,
                MissingFieldFound = null,
                HeaderValidated = null,
                IgnoreBlankLines = true,
                TrimOptions = TrimOptions.Trim,
            };
            using var csv = new CsvReader(reader, config);
            if (!await csv.ReadAsync() || !csv.ReadHeader())
                throw new FileHandleException("File CSV rỗng hoặc không có header");

            var headers = csv.HeaderRecord;
            if (headers == null)
                throw new FileHandleException("File CSV không có header");

            while (await csv.ReadAsync())
            {
                try
                {
                    var rowData = new Dictionary<string, string>();
                    foreach (var header in headers)
                    {
                        rowData[header] = csv.GetField(header) ?? string.Empty;
                    }
                    var clientData = _columnMappingService.ApplyMapping(rowData, mappings);
                    importData.Add(clientData);
                }
                catch (Exception ex)
                {
                    SharedSerilog.Warning("Error processing csv line: {Error}", ex.Message);
                }
            }
            return importData;
        }

        private async Task<List<ImportClientData>> ProcessExcelFileWithMappingAsync(Stream fileStream, List<ColumnMappingItemModel> mappings)
        {
            await Task.Yield();

            var importData = new List<ImportClientData>();
            using var package = new ExcelPackage(fileStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
                return importData;

            var colCount = worksheet.Dimension.End.Column;
            var rowCount = worksheet.Dimension.End.Row;
            var headers = new List<string>();
            for (int col = 1; col <= colCount; col++)
            {
                headers.Add(worksheet.Cells[1, col].Text?.Trim() ?? string.Empty);
            }
            for (int row = 2; row <= rowCount; row++)
            {
                try
                {
                    var rowData = new Dictionary<string, string>();
                    for (int col = 1; col <= colCount; col++)
                    {
                        var header = headers[col - 1];
                        var value = worksheet.Cells[row, col].Text?.Trim() ?? string.Empty;
                        rowData[header] = value;
                    }
                    var clientData = _columnMappingService.ApplyMapping(rowData, mappings);
                    importData.Add(clientData);
                }
                catch (Exception ex)
                {
                    SharedSerilog.Warning("Error processing excel row {Row}: {Error}", row, ex.Message);
                }
            }
            return importData;
        }

        private async Task<List<string>> GetCsvHeadersAsync(Stream fileStream)
        {
            using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                BadDataFound = null,
                MissingFieldFound = null,
                HeaderValidated = null,
                IgnoreBlankLines = true,
                TrimOptions = TrimOptions.Trim,
            };
            using var csv = new CsvReader(reader, config);
            if (!await csv.ReadAsync() || !csv.ReadHeader())
                return new List<string>();
            var headers = csv.HeaderRecord;
            return headers?.ToList() ?? new List<string>();
        }

        private async Task<List<string>> GetExcelHeadersAsync(Stream fileStream)
        {
            await Task.Yield();

            using var package = new ExcelPackage(fileStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();
            var headers = new List<string>();
            if (worksheet != null)
            {
                var colCount = worksheet.Dimension.End.Column;
                for (int col = 1; col <= colCount; col++)
                {
                    headers.Add(worksheet.Cells[1, col].Text?.Trim() ?? string.Empty);
                }
            }
            return headers;
        }

        #endregion

        #region Helper Methods

        private async Task<BaseResponse<List<ImportClientData>>> ProcessFileByTypeAsync(
            Stream fileStream,
            ImportFileType fileType,
            Func<Stream, Task<List<ImportClientData>>> csvProcessor,
            Func<Stream, Task<List<ImportClientData>>> excelProcessor)
        {
            try
            {
                var importData = fileType switch
                {
                    ImportFileType.CSV => await csvProcessor(fileStream),
                    ImportFileType.Excel => await excelProcessor(fileStream),
                    _ => throw new NotSupportedException("Loại file không được hỗ trợ")
                };

                SharedSerilog.Information("Processed import file with {Count} records", importData.Count);
                return Helper.CreateSuccessResponse(importData, $"Xử lý thành công {importData.Count} bản ghi");
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error processing import file");
                throw new FileHandleException("Lỗi khi xử lý file import", ex);
            }

        }
        #endregion
    }
}