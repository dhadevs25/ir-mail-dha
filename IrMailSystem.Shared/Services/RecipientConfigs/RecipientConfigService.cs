using AutoMapper;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using IrMailSystem.Shared.Repositories;
using Microsoft.Extensions.Logging;
using System.Net;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Helpers;

namespace IrMailSystem.Shared.Services.RecipientConfigs
{
    public interface IRecipientConfigService
    {
        Task<BaseResponse<int>> UpsertAsync(RecipientConfigModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<RecipientConfigResponseModel?>> GetByIdAsync(int id);
        Task<BaseResponse<RecipientConfigResponseModel?>> GetByCodeAsync(string configCode);
        Task<BaseResponse<List<RecipientConfigResponseModel>>> GetAllAsync(RecipientConfigFilterModel filter);
        Task<BaseResponse<List<RecipientConfigResponseModel>>> GetByTypeAsync(string configType);
        Task<BaseResponse<bool>> UpdateStatusAsync(int id, bool isActive, int actorId);
        Task<BaseResponse<bool>> SetAsBaseConfigAsync(int configId, int actorId);
        Task<BaseResponse<RecipientConfigResponseModel?>> GetBaseConfigByTypeAsync(string configType);
        Task<BaseResponse<RecipientConfigResponseModel>> CloneConfigAsync(int sourceConfigId, string newConfigName, int actorId);
        Task<BaseResponse<TPaging<RecipientConfigResponseModel>>> GetPagingAsync(RecipientConfigFilterModel filter);
    }

    /// <summary>
    /// Service implementation cho RecipientConfig - sử dụng MessageCodes có sẵn
    /// </summary>
    public class RecipientConfigService : IRecipientConfigService
    {
        private readonly IRecipientConfigRepository _repository;
        private readonly IMapper _mapper;

        public RecipientConfigService(
            IRecipientConfigRepository repository,
            IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<BaseResponse<int>> UpsertAsync(RecipientConfigModel model)
        {
            // Validation
            var validationResult = ValidateModel(model);
            if (!validationResult.IsValid)
                throw new DomainValidationException(validationResult.ErrorResponse?.Message ?? "Validation error");

            RecipientConfig entity;
            bool isUpdate = model.Id > 0;

            if (isUpdate)
            {
                var existingEntity = await GetExistingEntityAsync(model.Id);
                if (existingEntity == null)
                    throw new NotFoundException("RecipientConfig không tồn tại");

                UpdateEntityFromModel(existingEntity, model);
                await _repository.UpdateAsync(existingEntity);
                entity = existingEntity;
            }
            else
            {
                entity = await CreateNewEntityAsync(model);
            }

            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"{(isUpdate ? "Updated" : "Created")} RecipientConfig with ID: {entity.Id}");

            return Helper.CreateSuccessResponse(entity.Id, isUpdate ? MessageCodes.Common.UpdateSuccess : MessageCodes.Common.CreateSuccess);
        }

        public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("RecipientConfig không tồn tại");

            if (!await CanDeleteBaseConfigAsync(entity))
                throw new DomainValidationException("Không thể xóa cấu hình cơ bản duy nhất");

            var success = await _repository.DeleteAsync(id, actorId);
            if (success)
            {
                await _repository.SaveChangesAsync();
                SharedSerilog.Information($"Deleted RecipientConfig with ID: {id}");
            }

            return Helper.CreateSuccessResponse(success, success ? MessageCodes.Common.DeleteSuccess : MessageCodes.Common.DeleteFailed);
        }

        public async Task<BaseResponse<RecipientConfigResponseModel?>> GetByIdAsync(int id)
        {
            var entity = await _repository.GetWithFullDetailsAsync(id);
            if (entity == null)
                throw new NotFoundException("RecipientConfig không tồn tại");

            var dto = _mapper.Map<RecipientConfigResponseModel>(entity);
            return new BaseResponse<RecipientConfigResponseModel?> { Success = true, Data = dto, MessageCode = MessageCodes.Common.GetSuccess };
        }

        public async Task<BaseResponse<RecipientConfigResponseModel?>> GetByCodeAsync(string configCode)
        {
            if (string.IsNullOrEmpty(configCode))
                throw new DomainValidationException("ConfigCode không được để trống");

            var entity = await _repository.GetByCodeAsync(configCode);
            if (entity == null)
                throw new NotFoundException("RecipientConfig không tồn tại");

            var dto = _mapper.Map<RecipientConfigResponseModel>(entity);
            return new BaseResponse<RecipientConfigResponseModel?> { Success = true, Data = dto, MessageCode = MessageCodes.Common.GetSuccess };
        }

        public async Task<BaseResponse<List<RecipientConfigResponseModel>>> GetAllAsync(RecipientConfigFilterModel filter)
        {
            var entities = await _repository.GetActiveConfigsAsync();
            entities = ApplyFilters(entities, filter);
            var dtos = _mapper.Map<List<RecipientConfigResponseModel>>(entities);
            return Helper.CreateSuccessResponse(dtos, MessageCodes.Common.GetSuccess);
        }

        public async Task<BaseResponse<List<RecipientConfigResponseModel>>> GetByTypeAsync(string configType)
        {
            if (string.IsNullOrEmpty(configType))
                throw new DomainValidationException("ConfigType không được để trống");

            if (!RecipientConfigTypes.IsValidType(configType))
                throw new DomainValidationException("ConfigType không hợp lệ");

            var entities = await _repository.GetByTypeAsync(configType);
            var dtos = _mapper.Map<List<RecipientConfigResponseModel>>(entities);
            return Helper.CreateSuccessResponse(dtos, MessageCodes.Common.GetSuccess);
        }

        public async Task<BaseResponse<bool>> UpdateStatusAsync(int id, bool isActive, int actorId)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("RecipientConfig không tồn tại");

            entity.IsDeleted = !isActive;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = actorId;

            await _repository.UpdateAsync(entity);
            await _repository.SaveChangesAsync();

            SharedSerilog.Information($"Updated status for RecipientConfig {id} to {isActive}");
            return Helper.CreateSuccessResponse(true, MessageCodes.Common.UpdateSuccess);
        }

        public async Task<BaseResponse<bool>> SetAsBaseConfigAsync(int configId, int actorId)
        {
            var entity = await _repository.GetByIdAsync(configId);
            if (entity == null)
                throw new NotFoundException("RecipientConfig không tồn tại");

            await UnsetOtherBaseConfigsAsync(entity.ConfigType, configId, actorId);
            await SetAsBaseAsync(entity, actorId);

            SharedSerilog.Information($"Set RecipientConfig {configId} as base config");
            return Helper.CreateSuccessResponse(true, MessageCodes.Common.UpdateSuccess);
        }

        public async Task<BaseResponse<RecipientConfigResponseModel?>> GetBaseConfigByTypeAsync(string configType)
        {
            if (!RecipientConfigTypes.IsValidType(configType))
                throw new DomainValidationException("ConfigType không hợp lệ");

            var entity = await _repository.GetBaseConfigByTypeAsync(configType);
            if (entity == null)
                throw new NotFoundException("Không tìm thấy cấu hình cơ bản cho loại này");

            var dto = _mapper.Map<RecipientConfigResponseModel>(entity);
            return new BaseResponse<RecipientConfigResponseModel?> { Success = true, Data = dto, MessageCode = MessageCodes.Common.GetSuccess };
        }

        public async Task<BaseResponse<RecipientConfigResponseModel>> CloneConfigAsync(int sourceConfigId, string newConfigName, int actorId)
        {
            var sourceEntity = await _repository.GetWithFullDetailsAsync(sourceConfigId);
            if (sourceEntity == null)
                throw new NotFoundException("Cấu hình nguồn không tồn tại");

            var newEntity = await CreateClonedEntityAsync(sourceEntity, newConfigName, actorId);
            var dto = _mapper.Map<RecipientConfigResponseModel>(newEntity);

            SharedSerilog.Information($"Cloned RecipientConfig from {sourceConfigId} to {newEntity.Id}");
            return Helper.CreateSuccessResponse(dto, MessageCodes.Common.CreateSuccess);
        }

        public async Task<BaseResponse<TPaging<RecipientConfigResponseModel>>> GetPagingAsync(RecipientConfigFilterModel filter)
        {
            if (filter.PageIndex < 1 || filter.PageSize < 1)
                throw new DomainValidationException("Tham số phân trang không hợp lệ");

            var (data, total) = await _repository.GetPagedWithSearchAsync(
                filter.PageIndex, filter.PageSize, filter.GlobalSearch, filter.ConfigType);

            var dtos = data?.Any() == true ? _mapper.Map<List<RecipientConfigResponseModel>>(data) : new List<RecipientConfigResponseModel>();

            var paging = new TPaging<RecipientConfigResponseModel>
            {
                Items = dtos,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize,
                TotalRecords = total,
                TotalRecordsPerPage = filter.PageSize,
                Pages = filter.PageSize > 0 ? (int)Math.Ceiling((double)total / filter.PageSize) : 0
            };

            return Helper.CreateSuccessResponse(paging, MessageCodes.Common.GetSuccess);
        }

        #region Private Helper Methods

        private (bool IsValid, BaseResponse<int> ErrorResponse) ValidateModel(RecipientConfigModel model)
        {
            if (string.IsNullOrEmpty(model.ConfigType))
                throw new DomainValidationException("ConfigType là bắt buộc");

            if (!RecipientConfigTypes.IsValidType(model.ConfigType))
                throw new DomainValidationException("ConfigType không hợp lệ");

            return (true, null!);
        }

        private async Task<RecipientConfig?> GetExistingEntityAsync(int? id)
        {
            return id.HasValue ? await _repository.GetByIdAsync(id.Value) : null;
        }

        private static void UpdateEntityFromModel(RecipientConfig entity, RecipientConfigModel model)
        {
            entity.ConfigType = model.ConfigType;
            entity.ConfigName = model.ConfigName;
            entity.IsBase = model.IsBase;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = model.ActorId ?? 0;
        }

        private async Task<RecipientConfig> CreateNewEntityAsync(RecipientConfigModel model)
        {
            var entity = new RecipientConfig
            {
                ConfigType = model.ConfigType,
                ConfigName = model.ConfigName,
                IsBase = model.IsBase,
                ConfigCode = await GenerateUniqueConfigCodeAsync(model.ConfigType),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = model.ActorId ?? 0
            };

            return await _repository.AddAsync(entity);
        }

        private async Task<bool> CanDeleteBaseConfigAsync(RecipientConfig entity)
        {
            if (!entity.IsBase) return true;

            var baseConfigs = await _repository.GetByTypeAsync(entity.ConfigType);
            return baseConfigs.Count(c => c.IsBase) > 1;
        }

        private static List<RecipientConfig> ApplyFilters(List<RecipientConfig> entities, RecipientConfigFilterModel filter)
        {
            if (!string.IsNullOrEmpty(filter.ConfigType))
            {
                entities = entities.Where(e => e.ConfigType == filter.ConfigType).ToList();
            }

            if (filter.IsBase.HasValue)
            {
                entities = entities.Where(e => e.IsBase == filter.IsBase.Value).ToList();
            }

            return entities;
        }

        private async Task UnsetOtherBaseConfigsAsync(string configType, int excludeId, int actorId)
        {
            var otherBaseConfigs = await _repository.GetByTypeAsync(configType);
            foreach (var config in otherBaseConfigs.Where(c => c.IsBase && c.Id != excludeId))
            {
                config.IsBase = false;
                config.UpdatedAt = DateTime.UtcNow;
                config.UpdatedBy = actorId;
                await _repository.UpdateAsync(config);
            }

            // Save changes after updating all configs
            if (otherBaseConfigs.Any(c => c.IsBase && c.Id != excludeId))
            {
                await _repository.SaveChangesAsync();
            }
        }

        private async Task SetAsBaseAsync(RecipientConfig entity, int actorId)
        {
            entity.IsBase = true;
            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = actorId;

            await _repository.UpdateAsync(entity);
            await _repository.SaveChangesAsync();
        }

        private async Task<RecipientConfig> CreateClonedEntityAsync(RecipientConfig sourceEntity, string newConfigName, int actorId)
        {
            var newEntity = new RecipientConfig
            {
                ConfigType = sourceEntity.ConfigType,
                ConfigName = newConfigName,
                IsBase = false, // Cloned configs are never base
                ConfigCode = await GenerateUniqueConfigCodeAsync(sourceEntity.ConfigType),
                CreatedAt = DateTime.UtcNow,
                CreatedBy = actorId
            };

            var savedEntity = await _repository.AddAsync(newEntity);
            await _repository.SaveChangesAsync();

            return savedEntity;
        }

        private async Task<string> GenerateUniqueConfigCodeAsync(string configType)
        {
            var prefix = GetConfigTypePrefix(configType);
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            var baseCode = $"{prefix}_{timestamp}";

            var counter = 1;
            var configCode = baseCode;

            while (await _repository.IsCodeExistsAsync(configCode))
            {
                configCode = $"{baseCode}_{counter:D2}";
                counter++;
            }

            return configCode;
        }

        private static string GetConfigTypePrefix(string configType)
        {
            return configType switch
            {
                RecipientConfigTypes.EMAIL_LIST => "EML",
                RecipientConfigTypes.CLIENT_GROUP => "CGR",
                RecipientConfigTypes.DYNAMIC_FILTER => "DFT",
                RecipientConfigTypes.API_INTEGRATION => "API",
                RecipientConfigTypes.MANUAL_SELECTION => "MAN",
                _ => "CFG"
            };
        }

        #endregion
    }
}