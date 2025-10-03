using AutoMapper;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Repositories;

namespace IrMailSystem.Shared.Services.RecipientConfigs
{
    public interface IClientGroupConfigService
    {
        Task<BaseResponse<int>> UpsertAsync(ClientGroupConfigModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<ClientGroupConfigResponseModel?>> GetByIdAsync(int id);
        Task<BaseResponse<List<ClientGroupConfigResponseModel>>> GetByConfigIdAsync(int recipientConfigId);
        Task<BaseResponse<TPaging<ClientGroupConfigResponseModel>>> GetPagingAsync(ClientGroupConfigFilterModel filter);
        Task<BaseResponse<bool>> BulkDeleteAsync(List<int> ids, int actorId);
        Task<BaseResponse<bool>> BulkCreateAsync(BulkCreateClientGroupConfigRequest request);
        Task<BaseResponse<bool>> IsGroupExistsInConfigAsync(int groupId, int recipientConfigId);
    }

    public class ClientGroupConfigService : IClientGroupConfigService
    {
        private readonly IClientGroupConfigRepository _repository;
        private readonly IRecipientConfigRepository _configRepository;
        private readonly IMapper _mapper;

        public ClientGroupConfigService(
            IClientGroupConfigRepository repository,
            IRecipientConfigRepository configRepository,
            IMapper mapper)
        {
            _repository = repository;
            _configRepository = configRepository;
            _mapper = mapper;
        }

        public async Task<BaseResponse<int>> UpsertAsync(ClientGroupConfigModel model)
        {
            // Validation
            if (model.RecipientConfigId <= 0)
                throw new DomainValidationException("RecipientConfigId là bắt buộc");

            if (model.GroupId <= 0)
                throw new DomainValidationException("GroupId là bắt buộc");

            // Check if config exists
            var configExists = await _configRepository.ExistsAsync(model.RecipientConfigId);
            if (!configExists)
                throw new NotFoundException("RecipientConfig không tồn tại");

            ClientGroupConfig? entity;
            bool isUpdate = model.Id.HasValue && model.Id > 0;

            if (isUpdate)
            {
                entity = await _repository.GetByIdAsync(model.Id!.Value);
                if (entity == null)
                    throw new NotFoundException("ClientGroupConfig không tồn tại");

                var duplicateExists = await _repository.IsGroupExistsInConfigAsync(model.GroupId, model.RecipientConfigId, model.Id);
                if (duplicateExists)
                    throw new ConflictException("GroupId đã tồn tại trong cấu hình này");

                entity.GroupId = model.GroupId;
                entity.UpdatedAt = DateTime.UtcNow;
                entity.UpdatedBy = model.ActorId;

                await _repository.UpdateAsync(entity);
            }
            else
            {
                var duplicateExists = await _repository.IsGroupExistsInConfigAsync(model.GroupId, model.RecipientConfigId);
                if (duplicateExists)
                    throw new ConflictException("GroupId đã tồn tại trong cấu hình này");

                entity = new ClientGroupConfig
                {
                    RecipientConfigId = model.RecipientConfigId,
                    GroupId = model.GroupId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = model.ActorId
                };

                entity = await _repository.AddAsync(entity);
            }

            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"ClientGroupConfig {(isUpdate ? "updated" : "created")}: {entity.Id}");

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
                throw new NotFoundException("ClientGroupConfig không tồn tại");

            var success = await _repository.DeleteAsync(id, actorId);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"ClientGroupConfig deleted: {id} by {actorId}");

            return new BaseResponse<bool>
            {
                Success = success,
                Data = success,
                Message = success ? "Xóa thành công" : "Không thể xóa",
                MessageCode = success ? MessageCodes.Common.Success : MessageCodes.Common.Failed
            };
        }

        public async Task<BaseResponse<ClientGroupConfigResponseModel?>> GetByIdAsync(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("ClientGroupConfig không tồn tại");

            var dto = _mapper.Map<ClientGroupConfigResponseModel>(entity);
            return new BaseResponse<ClientGroupConfigResponseModel?>
            {
                Success = true,
                Data = dto,
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<List<ClientGroupConfigResponseModel>>> GetByConfigIdAsync(int recipientConfigId)
        {
            var entities = await _repository.GetByRecipientConfigIdAsync(recipientConfigId);
            var dtos = _mapper.Map<List<ClientGroupConfigResponseModel>>(entities);
            return new BaseResponse<List<ClientGroupConfigResponseModel>>
            {
                Success = true,
                Data = dtos,
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<TPaging<ClientGroupConfigResponseModel>>> GetPagingAsync(ClientGroupConfigFilterModel filter)
        {
            var entities = filter.RecipientConfigId.HasValue
                ? await _repository.GetByRecipientConfigIdAsync(filter.RecipientConfigId.Value)
                : await _repository.GetAllAsync();

            if (filter.GroupId.HasValue)
            {
                entities = entities.Where(e => e.GroupId == filter.GroupId.Value).ToList();
            }

            var totalCount = entities.Count;
            var pagedData = entities
                .Skip((filter.PageIndex - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToList();

            var dtos = _mapper.Map<List<ClientGroupConfigResponseModel>>(pagedData);

            var paging = new TPaging<ClientGroupConfigResponseModel>
            {
                Items = dtos,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize,
                TotalRecords = totalCount,
                Pages = (int)Math.Ceiling((double)totalCount / filter.PageSize)
            };

            return new BaseResponse<TPaging<ClientGroupConfigResponseModel>>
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

            SharedSerilog.Information($"Bulk deleted {successCount}/{ids.Count} ClientGroupConfigs");

            return new BaseResponse<bool>
            {
                Success = successCount > 0,
                Data = successCount > 0,
                Message = $"Xóa thành công {successCount}/{ids.Count} client group config",
                MessageCode = MessageCodes.Common.Success
            };
        }

        public async Task<BaseResponse<bool>> BulkCreateAsync(BulkCreateClientGroupConfigRequest request)
        {
            int totalCount = request.GroupIds.Count;
            int successCount = 0;
            int failedCount = 0;
            List<string> errors = new();
            List<string> duplicates = new();

            // Check if config exists
            var configExists = await _configRepository.ExistsAsync(request.RecipientConfigId);
            if (!configExists)
                throw new NotFoundException("RecipientConfig không tồn tại");

            // Get existing groupIds for duplicate check
            var existingGroups = await _repository.GetByRecipientConfigIdAsync(request.RecipientConfigId);
            var existingGroupIds = new HashSet<int>(existingGroups.Select(g => g.GroupId));

            var entitiesToAdd = new List<ClientGroupConfig>();
            var processedGroupIds = new HashSet<int>();

            foreach (var groupId in request.GroupIds)
            {
                // Validate groupId
                if (groupId <= 0)
                {
                    failedCount++;
                    errors.Add("GroupId không hợp lệ");
                    continue;
                }

                // Check for duplicates in existing data
                if (existingGroupIds.Contains(groupId))
                {
                    failedCount++;
                    duplicates.Add(groupId.ToString());
                    continue;
                }

                // Check for duplicates in current batch
                if (processedGroupIds.Contains(groupId))
                {
                    failedCount++;
                    duplicates.Add(groupId.ToString());
                    continue;
                }

                processedGroupIds.Add(groupId);

                var entity = new ClientGroupConfig
                {
                    RecipientConfigId = request.RecipientConfigId,
                    GroupId = groupId,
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

            SharedSerilog.Information($"Bulk created {successCount}/{totalCount} ClientGroupConfigs for config {request.RecipientConfigId}");

            string message = successCount > 0
                ? $"Tạo thành công {successCount}/{totalCount} client group config"
                : "Không có client group config nào được tạo";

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

        public async Task<BaseResponse<bool>> IsGroupExistsInConfigAsync(int groupId, int recipientConfigId)
        {
            var exists = await _repository.IsGroupExistsInConfigAsync(groupId, recipientConfigId);
            return new BaseResponse<bool>
            {
                Success = true,
                Data = exists,
                MessageCode = MessageCodes.Common.Success
            };
        }
    }
}