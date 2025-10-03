using AutoMapper;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Repositories;
using System.Net;

namespace IrMailSystem.Shared.Services.RecipientConfigs
{
    /// <summary>
    /// Interface cho ClientConfig Service
    /// </summary>
    public interface IClientConfigService
    {
        Task<BaseResponse<int>> UpsertAsync(ClientConfigModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<ClientConfigModel?>> GetByIdAsync(int id);
        Task<BaseResponse<List<ClientConfigModel>>> GetByConfigIdAsync(int recipientConfigId);
        Task<BaseResponse<TPaging<ClientConfigModel>>> GetPagingAsync(ClientConfigFilterModel filter);
        Task<BaseResponse<bool>> BulkDeleteAsync(List<int> ids, int actorId);
        Task<BaseResponse<bool>> BulkCreateAsync(BulkCreateClientConfigRequest request);
        Task<BaseResponse<bool>> IsClientIdExistsAsync(string clientId, int recipientConfigId);
    }

    /// <summary>
    /// Service implementation cho ClientConfig
    /// </summary>
    public class ClientConfigService : IClientConfigService
    {
        private readonly IClientConfigRepository _repository;
        private readonly IRecipientConfigRepository _configRepository;
        private readonly IMapper _mapper;

        public ClientConfigService(
            IClientConfigRepository repository,
            IRecipientConfigRepository configRepository,
            IMapper mapper)
        {
            _repository = repository;
            _configRepository = configRepository;
            _mapper = mapper;
        }

        public async Task<BaseResponse<int>> UpsertAsync(ClientConfigModel model)
        {
            // Validation
            if (model.RecipientConfigId <= 0)
                throw new DomainValidationException("RecipientConfigId là bắt buộc");

            if (string.IsNullOrEmpty(model.ClientId))
                throw new DomainValidationException("ClientId là bắt buộc");

            // Check if config exists
            var configExists = await _configRepository.ExistsAsync(model.RecipientConfigId);
            if (!configExists)
                throw new NotFoundException("RecipientConfig không tồn tại");

            ClientConfig? entity;
            var id = model.Id ?? 0;
            bool isUpdate = id > 0;

            if (isUpdate)
            {
                entity = await _repository.GetByIdAsync(id);
                if (entity == null)
                    throw new NotFoundException("ClientConfig không tồn tại");

                var duplicateExists = await _repository.IsClientExistsAsync(model.ClientId, model.RecipientConfigId, id);
                if (duplicateExists)
                    throw new ConflictException("ClientId đã tồn tại trong cấu hình này");

                // Map updates
                entity.ClientId = model.ClientId;
                entity.UpdatedAt = DateTime.UtcNow;
                entity.UpdatedBy = model.ActorId;

                await _repository.UpdateAsync(entity);
            }
            else
            {
                var duplicateExists = await _repository.IsClientExistsAsync(model.ClientId, model.RecipientConfigId);
                if (duplicateExists)
                    throw new ConflictException("ClientId đã tồn tại trong cấu hình này");

                entity = new ClientConfig
                {
                    RecipientConfigId = model.RecipientConfigId,
                    ClientId = model.ClientId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = model.ActorId
                };

                entity = await _repository.AddAsync(entity);
            }

            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"ClientConfig {(isUpdate ? "updated" : "created")}: {entity.Id} by {model.ActorId}");

            return new BaseResponse<int>
            {
                Success = true,
                Data = entity.Id,
                Message = isUpdate ? "Cập nhật thành công" : "Tạo mới thành công",
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("ClientConfig không tồn tại");

            var success = await _repository.DeleteAsync(id, actorId);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"ClientConfig deleted: {id} by {actorId}");

            return new BaseResponse<bool>
            {
                Success = success,
                Data = success,
                Message = success ? "Xóa thành công" : "Không thể xóa",
                MessageCode = success ? MessageCodes.Common.Success : MessageCodes.Common.Failed
            };
        }

        public async Task<BaseResponse<ClientConfigModel?>> GetByIdAsync(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("ClientConfig không tồn tại");

            var dto = _mapper.Map<ClientConfigModel>(entity);
            return new BaseResponse<ClientConfigModel?>
            {
                Success = true,
                Data = dto,
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<List<ClientConfigModel>>> GetByConfigIdAsync(int recipientConfigId)
        {
            var entities = await _repository.GetByRecipientConfigIdAsync(recipientConfigId);
            var dtos = _mapper.Map<List<ClientConfigModel>>(entities);
            return new BaseResponse<List<ClientConfigModel>>
            {
                Success = true,
                Data = dtos,
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<TPaging<ClientConfigModel>>> GetPagingAsync(ClientConfigFilterModel filter)
        {
            var entities = filter.RecipientConfigId.HasValue
                ? await _repository.GetByRecipientConfigIdAsync(filter.RecipientConfigId.Value)
                : await _repository.GetAllAsync();

            if (!string.IsNullOrEmpty(filter.GlobalSearch))
            {
                entities = entities.Where(e => e.ClientId.Contains(filter.GlobalSearch, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var totalCount = entities.Count;
            var pagedData = entities
                .Skip((filter.PageIndex - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToList();

            var dtos = _mapper.Map<List<ClientConfigModel>>(pagedData);

            var paging = new TPaging<ClientConfigModel>
            {
                Items = dtos,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize,
                TotalRecords = totalCount,
                Pages = (int)Math.Ceiling((double)totalCount / filter.PageSize)
            };

            return new BaseResponse<TPaging<ClientConfigModel>>
            {
                Success = true,
                Data = paging,
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<bool>> BulkDeleteAsync(List<int> ids, int actorId)
        {
            if (!ids.Any())
                throw new DomainValidationException("Danh sách ID không được để trống");

            var successCount = 0;
            foreach (var id in ids)
            {
                var success = await _repository.DeleteAsync(id, actorId);
                if (success) successCount++;
            }

            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"Bulk deleted {successCount}/{ids.Count} ClientConfigs");

            return new BaseResponse<bool>
            {
                Success = successCount > 0,
                Data = successCount > 0,
                Message = $"Xóa thành công {successCount}/{ids.Count} client config",
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<bool>> BulkCreateAsync(BulkCreateClientConfigRequest request)
        {
            int totalCount = request.ClientIds.Count;
            int successCount = 0;
            int failedCount = 0;
            List<string> errors = new();
            List<string> duplicates = new();

            // Check if config exists
            var configExists = await _configRepository.ExistsAsync(request.RecipientConfigId);
            if (!configExists)
                throw new NotFoundException("RecipientConfig không tồn tại");

            // Get existing clientIds for duplicate check
            var existingClients = await _repository.GetByRecipientConfigIdAsync(request.RecipientConfigId);
            var existingClientIds = new HashSet<string>(existingClients.Select(c => c.ClientId), StringComparer.OrdinalIgnoreCase);

            var entitiesToAdd = new List<ClientConfig>();
            var processedClientIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var clientId in request.ClientIds)
            {
                // Validate clientId
                if (string.IsNullOrEmpty(clientId))
                {
                    failedCount++;
                    errors.Add("ClientId rỗng");
                    continue;
                }

                // Check for duplicates in existing data
                if (existingClientIds.Contains(clientId))
                {
                    failedCount++;
                    duplicates.Add(clientId);
                    continue;
                }

                // Check for duplicates in current batch
                if (processedClientIds.Contains(clientId))
                {
                    failedCount++;
                    duplicates.Add(clientId);
                    continue;
                }

                processedClientIds.Add(clientId);

                var entity = new ClientConfig
                {
                    RecipientConfigId = request.RecipientConfigId,
                    ClientId = clientId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = request.ActorId
                };

                entitiesToAdd.Add(entity);
                successCount++;
            }

            // Bulk insert successful items
            if (entitiesToAdd.Any())
            {
                await _repository.AddRangeAsync(entitiesToAdd);
                await _repository.SaveChangesAsync();
            }

            SharedSerilog.Information($"Bulk created {successCount}/{totalCount} ClientConfigs for config {request.RecipientConfigId}");

            string message = successCount > 0
                ? $"Tạo thành công {successCount}/{totalCount} client config"
                : "Không có client config nào được tạo";

            if (duplicates.Count > 0)
                message += $". Duplicates: {string.Join(", ", duplicates)}";
            if (errors.Count > 0)
                message += $". Errors: {string.Join(", ", errors)}";

            return new BaseResponse<bool>
            {
                Success = successCount > 0,
                Data = successCount > 0,
                Message = message,
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<bool>> IsClientIdExistsAsync(string clientId, int recipientConfigId)
        {
            var exists = await _repository.IsClientExistsAsync(clientId, recipientConfigId);
            return new BaseResponse<bool>
            {
                Success = true,
                Data = exists,
                MessageCode = MessageCodes.Common.Success
            };
        }
    }
}