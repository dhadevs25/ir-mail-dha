using AutoMapper;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Services.RecipientConfigs.Helpers;
using IrMailSystem.Shared.Helpers;

namespace IrMailSystem.Shared.Services.RecipientConfigs
{
    /// <summary>
    /// Interface cho ImportedClient Service
    /// </summary>
    public interface IImportedClientService
    {
        Task<BaseResponse<int>> CreateAsync(CreateImportedClientRequest request);
        Task<BaseResponse<int>> UpdateAsync(UpdateImportedClientRequest request);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<ImportedClientResponseModel?>> GetByIdAsync(int id);
        Task<BaseResponse<List<ImportedClientResponseModel>>> GetByConfigIdAsync(int recipientConfigId);
        Task<BaseResponse<TPaging<ImportedClientResponseModel>>> GetPagingAsync(ImportedClientFilterModel filter);
        Task<BaseResponse<BulkImportClientResponseModel>> BulkImportAsync(BulkImportClientRequest request);
        Task<BaseResponse<bool>> BulkDeleteAsync(List<int> ids, int actorId);
        Task<BaseResponse<bool>> BulkDeleteByEmailsAsync(BulkDeleteImportedClientRequest request);
        Task<BaseResponse<bool>> DeleteByConfigIdAsync(int recipientConfigId, int actorId);
        Task<BaseResponse<List<ImportedClientResponseModel>>> FindDuplicatesByEmailAsync(int recipientConfigId);
        Task<BaseResponse<ValidateImportDataResponseModel>> ValidateImportDataAsync(ValidateImportDataRequest request);
        Task<BaseResponse<SearchImportedClientResponseModel>> SearchAsync(SearchImportedClientRequest request);
    }

    /// <summary>
    /// Service implementation cho ImportedClient
    /// </summary>
    public class ImportedClientService : IImportedClientService
    {
        private readonly IImportedClientRepository _repository;
        private readonly IRecipientConfigRepository _configRepository;
        private readonly IMapper _mapper;

        public ImportedClientService(
            IImportedClientRepository repository,
            IRecipientConfigRepository configRepository,
            IMapper mapper)
        {
            _repository = repository;
            _configRepository = configRepository;
            _mapper = mapper;
        }


        public async Task<BaseResponse<int>> CreateAsync(CreateImportedClientRequest request)
        {
            if (!await _configRepository.ExistsAsync(request.RecipientConfigId))
                throw new NotFoundException("RecipientConfig không tồn tại");

            await ValidateEmailDuplicateAsync(request.Email, request.RecipientConfigId);

            var entity = _mapper.Map<ImportedClient>(request);
            entity.CreatedAt = DateTime.UtcNow;
            entity.CreatedBy = request.ActorId;

            entity = await _repository.AddAsync(entity);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"ImportedClient created: {entity.Id}");
            return Helper.CreateSuccessResponse(entity.Id, Messages.Common.CreateSuccess);
        }

        public async Task<BaseResponse<int>> UpdateAsync(UpdateImportedClientRequest request)
        {
            if (!request.Id.HasValue || request.Id.Value <= 0)
                throw new DomainValidationException("Id là bắt buộc");

            var id = request.Id.Value;
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("ImportedClient không tồn tại");

            await ValidateEmailDuplicateAsync(request.Email, entity.RecipientConfigId, id);

            _mapper.Map(request, entity);
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = request.ActorId;

            await _repository.UpdateAsync(entity);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"ImportedClient updated: {entity.Id}");
            return Helper.CreateSuccessResponse(entity.Id, Messages.Common.UpdateSuccess);
        }

        public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("ImportedClient không tồn tại");

            var success = await _repository.DeleteAsync(id, actorId);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"ImportedClient deleted: {id}");
            return Helper.CreateSuccessResponse(success, success ? Messages.Common.DeleteSuccess : "Không thể xóa client");
        }

        public async Task<BaseResponse<ImportedClientResponseModel?>> GetByIdAsync(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("ImportedClient không tồn tại");

            var dto = _mapper.Map<ImportedClientResponseModel>(entity);
            return Helper.CreateSuccessResponse<ImportedClientResponseModel?>(dto);
        }

        public async Task<BaseResponse<List<ImportedClientResponseModel>>> GetByConfigIdAsync(int recipientConfigId)
        {
            var entities = await _repository.GetByRecipientConfigIdAsync(recipientConfigId);
            var dtos = _mapper.Map<List<ImportedClientResponseModel>>(entities);
            return Helper.CreateSuccessResponse(dtos);
        }

        public async Task<BaseResponse<TPaging<ImportedClientResponseModel>>> GetPagingAsync(ImportedClientFilterModel filter)
        {
            var (data, total) = await _repository.GetPagedWithSearchAsync(
                filter.RecipientConfigId, filter.PageIndex, filter.PageSize, filter.GlobalSearch);

            var dtos = _mapper.Map<List<ImportedClientResponseModel>>(data);
            var paging = new TPaging<ImportedClientResponseModel>
            {
                Items = dtos,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize,
                TotalRecords = total,
                Pages = (int)Math.Ceiling((double)total / filter.PageSize)
            };

            return Helper.CreateSuccessResponse(paging);
        }

        public async Task<BaseResponse<BulkImportClientResponseModel>> BulkImportAsync(BulkImportClientRequest request)
        {
            var result = new BulkImportClientResponseModel
            {
                TotalRecords = request.Clients.Count,
                ImportedCount = 0,
                SkippedCount = 0,
                ErrorCount = 0,
                Issues = new List<ImportClientIssueModel>(),
                ImportedClients = new List<ImportedClientResponseModel>()
            };
            if (!await _configRepository.ExistsAsync(request.RecipientConfigId))
                throw new NotFoundException("RecipientConfig không tồn tại");

            var existingEmails = new HashSet<string>(
                await _repository.GetEmailsByConfigIdAsync(request.RecipientConfigId),
                StringComparer.OrdinalIgnoreCase);

            var (entitiesToAdd, processResult) = ProcessImportData(request.Clients, request.RecipientConfigId, null, existingEmails);

            result.ImportedCount = entitiesToAdd.Count;
            result.SkippedCount = processResult.FailedCount;
            result.ErrorCount = processResult.Errors.Count;

            foreach (var error in processResult.Errors)
            {
                result.Issues.Add(new ImportClientIssueModel
                {
                    Message = error,
                    Type = ImportIssueType.Error,
                    Email = "",
                    RowIndex = 0
                });
            }

            foreach (var duplicate in processResult.Duplicates)
            {
                result.Issues.Add(new ImportClientIssueModel
                {
                    Message = $"Email trùng lặp: {duplicate}",
                    Type = ImportIssueType.Warning,
                    Email = duplicate,
                    RowIndex = 0
                });
            }

            foreach (var invalidEmail in processResult.InvalidEmails)
            {
                result.Issues.Add(new ImportClientIssueModel
                {
                    Message = $"Email không hợp lệ: {invalidEmail}",
                    Type = ImportIssueType.Error,
                    Email = invalidEmail,
                    RowIndex = 0
                });
            }

            if (entitiesToAdd.Any())
            {
                await _repository.AddRangeAsync(entitiesToAdd);
                await _repository.SaveChangesAsync();
                result.ImportedClients = _mapper.Map<List<ImportedClientResponseModel>>(entitiesToAdd);
            }

            result.Success = result.ImportedCount > 0;
            result.Message = result.Success
                ? $"Import thành công {result.ImportedCount}/{result.TotalRecords} client"
                : "Không có client nào được import";

            SharedSerilog.Information($"Bulk imported {result.ImportedCount}/{result.TotalRecords} clients to config {request.RecipientConfigId}");
            return Helper.CreateSuccessResponse(result, result.Message);
        }

        public async Task<BaseResponse<bool>> BulkDeleteAsync(List<int> ids, int actorId)
        {
            if (ids?.Any() != true)
                throw new DomainValidationException("Danh sách ID không được để trống");

            var successCount = await ProcessBulkDeleteAsync(ids, actorId);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"Bulk deleted {successCount}/{ids.Count} ImportedClients");
            return Helper.CreateSuccessResponse(successCount > 0, $"Xóa thành công {successCount}/{ids.Count} client");
        }

        public async Task<BaseResponse<bool>> BulkDeleteByEmailsAsync(BulkDeleteImportedClientRequest request)
        {
            if (request.Ids?.Any() != true)
                throw new DomainValidationException("Danh sách Id không được để trống");

            var successCount = await ProcessBulkDeleteAsync(request.Ids, 0);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"Bulk deleted {successCount}/{request.Ids.Count} ImportedClients by ids");
            return Helper.CreateSuccessResponse(successCount > 0, $"Xóa thành công {successCount}/{request.Ids.Count} client");
        }

        public async Task<BaseResponse<bool>> DeleteByConfigIdAsync(int recipientConfigId, int actorId)
        {
            var success = await _repository.DeleteByRecipientConfigIdAsync(recipientConfigId);
            if (success)
            {
                await _repository.SaveChangesAsync();
                SharedSerilog.Information($"Deleted all ImportedClients for config: {recipientConfigId}");
            }

            return Helper.CreateSuccessResponse(success, success ? "Xóa tất cả client thành công" : "Không thể xóa client");
        }

        public async Task<BaseResponse<List<ImportedClientResponseModel>>> FindDuplicatesByEmailAsync(int recipientConfigId)
        {
            var duplicates = await _repository.FindDuplicatesByEmailAsync(recipientConfigId);
            var dtos = _mapper.Map<List<ImportedClientResponseModel>>(duplicates);
            return Helper.CreateSuccessResponse(dtos);
        }

        public Task<BaseResponse<ValidateImportDataResponseModel>> ValidateImportDataAsync(ValidateImportDataRequest request)
        {
            var result = ProcessValidationData(request.Data);
            return Task.FromResult(Helper.CreateSuccessResponse(result));
        }

        public async Task<BaseResponse<SearchImportedClientResponseModel>> SearchAsync(SearchImportedClientRequest request)
        {
            var (data, total) = await _repository.GetPagedWithSearchAsync(
                request.RecipientConfigId, request.PageIndex, request.PageSize, request.SearchTerm);

            var response = new SearchImportedClientResponseModel
            {
                Items = _mapper.Map<List<ImportedClientResponseModel>>(data),
                TotalRecords = total,
                PageIndex = request.PageIndex,
                PageSize = request.PageSize,
                Pages = (int)Math.Ceiling((double)total / request.PageSize),
                SearchTerm = request.SearchTerm,
                RecipientConfigId = request.RecipientConfigId
            };

            return Helper.CreateSuccessResponse(response);
        }

        #region Private Helper Methods

        private async Task ValidateEmailDuplicateAsync(string email, int recipientConfigId, int? excludeId = null)
        {
            var duplicateExists = await _repository.IsEmailExistsAsync(email, recipientConfigId, excludeId);
            if (duplicateExists)
                throw new ConflictException("Email đã tồn tại trong cấu hình này");
        }

        private (List<ImportedClient> entities, ImportProcessResult result) ProcessImportData(
            List<ImportClientData> clients, int recipientConfigId, int? actorId, HashSet<string> existingEmails)
        {
            var entities = new List<ImportedClient>();
            var result = new ImportProcessResult();
            var processedEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in clients)
            {
                try
                {
                    if (!ValidateImportItem(item, existingEmails, processedEmails, result))
                        continue;

                    processedEmails.Add(item.Email);

                    // Use AutoMapper to convert ImportClientData -> ImportedClient
                    var entity = _mapper.Map<ImportedClient>(item);
                    entity.RecipientConfigId = recipientConfigId;
                    entity.CreatedAt = DateTime.UtcNow;
                    entity.CreatedBy = actorId;

                    entities.Add(entity);
                }
                catch (AutoMapperMappingException amex)
                {
                    result.FailedCount++;
                    var msg = $"Mapping error for {item.Email}: {amex.Message}";
                    result.Errors.Add(msg);
                    SharedSerilog.Error(amex, "AutoMapper mapping error for import item: {Email}", item.Email);
                }
                catch (Exception ex)
                {
                    result.FailedCount++;
                    var msg = $"Lỗi khi xử lý {item.Email}: {ex.Message}";
                    result.Errors.Add(msg);
                    SharedSerilog.Error(ex, "Error processing import item: {Email}", item.Email);
                }
            }

            return (entities, result);
        }

        private static bool ValidateImportItem(ImportClientData item, HashSet<string> existingEmails,
            HashSet<string> processedEmails, ImportProcessResult result)
        {
            if (string.IsNullOrEmpty(item.Email))
            {
                result.FailedCount++;
                result.InvalidEmails.Add("Email rỗng");
                return false;
            }

            if (!ImportValidationHelper.IsValidEmail(item.Email))
            {
                result.FailedCount++;
                result.InvalidEmails.Add(item.Email);
                return false;
            }

            if (existingEmails.Contains(item.Email) || processedEmails.Contains(item.Email))
            {
                result.FailedCount++;
                result.Duplicates.Add(item.Email);
                return false;
            }

            return true;
        }

        private async Task<int> ProcessBulkDeleteAsync(List<int> ids, int actorId)
        {
            var successCount = 0;
            foreach (var id in ids)
            {
                if (await _repository.DeleteAsync(id, actorId))
                    successCount++;
            }
            return successCount;
        }

        private static ValidateImportDataResponseModel ProcessValidationData(List<ImportClientData> importData)
        {
            var result = new ValidateImportDataResponseModel
            {
                TotalCount = importData.Count,
                ValidCount = 0,
                InvalidCount = 0,
                Issues = new List<ImportClientIssueModel>(),
                ValidData = new List<ImportClientData>(),
                InvalidData = new List<ImportClientData>()
            };

            var processedEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in importData)
            {
                bool isValid = true;

                if (string.IsNullOrEmpty(item.Email))
                {
                    result.Issues.Add(new ImportClientIssueModel
                    {
                        Message = "Email rỗng",
                        Type = ImportIssueType.Error,
                        Email = "",
                        RowIndex = item.RowIndex
                    });
                    isValid = false;
                }
                else if (!ImportValidationHelper.IsValidEmail(item.Email))
                {
                    result.Issues.Add(new ImportClientIssueModel
                    {
                        Message = $"Email không hợp lệ: {item.Email}",
                        Type = ImportIssueType.Error,
                        Email = item.Email,
                        RowIndex = item.RowIndex
                    });
                    isValid = false;
                }
                else if (processedEmails.Contains(item.Email))
                {
                    result.Issues.Add(new ImportClientIssueModel
                    {
                        Message = $"Email trùng lặp: {item.Email}",
                        Type = ImportIssueType.Warning,
                        Email = item.Email,
                        RowIndex = item.RowIndex
                    });
                    isValid = false;
                }
                else
                {
                    processedEmails.Add(item.Email);
                }

                if (isValid)
                {
                    result.ValidCount++;
                    result.ValidData.Add(item);
                }
                else
                {
                    result.InvalidCount++;
                    result.InvalidData.Add(item);
                }
            }

            result.IsValid = result.ValidCount > 0 && result.InvalidCount == 0;
            return result;
        }
        #endregion

        #region Helper Classes

        private class ImportProcessResult
        {
            public int FailedCount { get; set; }
            public List<string> InvalidEmails { get; set; } = new();
            public List<string> Duplicates { get; set; } = new();
            public List<string> Errors { get; set; } = new();
        }

        #endregion
    }
}