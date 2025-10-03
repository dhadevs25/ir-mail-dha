using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Templates;
using IrMailSystem.Shared.Repositories.Templates;
using IrMailSystem.Shared.Entities.Templates;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Extensions;
using AutoMapper;
using System.Net;

namespace IrMailSystem.Shared.Services.Templates
{
    public interface ITemplateGroupService
    {
        Task<BaseResponse<int>> CreateAsync(TemplateGroupCreateModel model);
        Task<BaseResponse<bool>> UpdateAsync(TemplateGroupUpdateModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<TemplateGroupModel?>> GetByIdAsync(int id);
        Task<BaseResponse<List<TemplateGroupModel>>> GetAllAsync();
        Task<BaseResponse<TPaging<TemplateGroupModel>>> GetPagingAsync(TemplateGroupFilterModel? filter);
    }

    public class TemplateGroupService : ITemplateGroupService
    {
        private readonly ITemplateGroupRepository _templateGroupRepository;
        private readonly IMapper _mapper;

        public TemplateGroupService(
            ITemplateGroupRepository templateGroupRepository,
            IMapper mapper)
        {
            _templateGroupRepository = templateGroupRepository;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<BaseResponse<int>> CreateAsync(TemplateGroupCreateModel model)
        {

            // Validate name uniqueness
            var nameExists = await _templateGroupRepository.IsNameExistsAsync(model.TemplateGroupName, null);
            if (nameExists)
            {
                throw new ConflictException("Tên nhóm template đã tồn tại");
            }

            // Create new group
            var templateGroup = new TemplateGroup
            {
                TemplateGroupName = model.TemplateGroupName,
                TemplateGroupDescription = model.Description,
                CreatedBy = model.ActorId,
                CreatedAt = DateTime.UtcNow
            };

            templateGroup = await _templateGroupRepository.AddAsync(templateGroup);
            await _templateGroupRepository.SaveChangesAsync();

            SharedSerilog.Information($"TemplateGroup created: {templateGroup.Id} by {model.ActorId}");

            return new BaseResponse<int>
            {
                Success = true,
                Message = "Tạo nhóm template thành công",
                MessageCode = MessageCodes.Common.Success,
                Code = (int)HttpStatusCode.OK,
                Data = templateGroup.Id
            };
        }

        public async Task<BaseResponse<bool>> UpdateAsync(TemplateGroupUpdateModel model)
        {

            // Find existing group
            var templateGroup = await _templateGroupRepository.GetByIdAsync(model.Id);
            if (templateGroup == null)
            {
                throw new NotFoundException("Không tìm thấy nhóm template");
            }

            // Validate name uniqueness if name changed
            if (!string.IsNullOrEmpty(model.TemplateGroupName) &&
                model.TemplateGroupName != templateGroup.TemplateGroupName)
            {
                var nameExists = await _templateGroupRepository.IsNameExistsAsync(model.TemplateGroupName, model.Id);
                if (nameExists)
                {
                    throw new ConflictException("Tên nhóm template đã tồn tại");
                }
            }

            // Update properties
            if (!string.IsNullOrEmpty(model.TemplateGroupName))
                templateGroup.TemplateGroupName = model.TemplateGroupName;

            if (model.Description != null)
                templateGroup.TemplateGroupDescription = model.Description;

            templateGroup.UpdatedBy = model.ActorId;
            templateGroup.UpdatedAt = DateTime.UtcNow;

            await _templateGroupRepository.UpdateAsync(templateGroup);
            await _templateGroupRepository.SaveChangesAsync();

            SharedSerilog.Information($"TemplateGroup updated: {model.Id} by {model.ActorId}");

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Cập nhật nhóm template thành công",
                MessageCode = MessageCodes.Common.Success,
                Code = (int)HttpStatusCode.OK,
                Data = true
            };
        }

        public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
        {

            var templateGroup = await _templateGroupRepository.GetByIdAsync(id);
            if (templateGroup == null)
            {
                throw new NotFoundException("Không tìm thấy nhóm template");
            }

            // Check if group has templates
            if (templateGroup.Templates != null && templateGroup.Templates.Any())
            {
                throw new DomainValidationException("Không thể xóa nhóm template đang chứa templates");
            }

            // Soft delete
            templateGroup.IsDeleted = true;
            templateGroup.UpdatedBy = actorId;
            templateGroup.UpdatedAt = DateTime.UtcNow;

            await _templateGroupRepository.UpdateAsync(templateGroup);
            await _templateGroupRepository.SaveChangesAsync();

            SharedSerilog.Information($"TemplateGroup deleted: {id} by {actorId}");

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Xóa nhóm template thành công",
                MessageCode = MessageCodes.Common.DeleteSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = true
            };
        }

        public async Task<BaseResponse<TemplateGroupModel?>> GetByIdAsync(int id)
        {
            var templateGroup = await _templateGroupRepository.GetByIdAsync(id);
            if (templateGroup == null)
            {
                throw new NotFoundException("Không tìm thấy nhóm template");
            }

            var model = _mapper.Map<TemplateGroupModel>(templateGroup);

            return new BaseResponse<TemplateGroupModel?>
            {
                Success = true,
                Message = "Lấy thông tin nhóm template thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = model
            };
        }

        public async Task<BaseResponse<List<TemplateGroupModel>>> GetAllAsync()
        {
            var templateGroups = await _templateGroupRepository.GetAllAsync();
            var models = _mapper.Map<List<TemplateGroupModel>>(templateGroups);

            return new BaseResponse<List<TemplateGroupModel>>
            {
                Success = true,
                Message = "Lấy danh sách nhóm template thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = models
            };
        }

        public async Task<BaseResponse<TPaging<TemplateGroupModel>>> GetPagingAsync(TemplateGroupFilterModel? filter)
        {

            // Set default filter if null
            filter ??= new TemplateGroupFilterModel();

            // Set default pagination if not provided
            if (filter.PageIndex <= 0) filter.PageIndex = 1;
            if (filter.PageSize <= 0) filter.PageSize = 10;

            // Count total records first (more efficient than loading all)
            var totalRecords = await _templateGroupRepository.CountAsync();

            // Get paged data with template count
            var pagedTemplateGroups = await _templateGroupRepository.GetPagedWithTemplateCountAsync(filter.PageIndex, filter.PageSize);
            var templateGroups = pagedTemplateGroups.AsQueryable();

            // Apply filters on the paged results
            if (!string.IsNullOrEmpty(filter.TemplateGroupName))
            {
                templateGroups = templateGroups.Where(tg => tg.TemplateGroupName.Contains(filter.TemplateGroupName, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(filter.TemplateGroupCode))
            {
                templateGroups = templateGroups.Where(tg => tg.TemplateGroupCode.Contains(filter.TemplateGroupCode, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(filter.GlobalSearch))
            {
                templateGroups = templateGroups.Where(tg =>
                    tg.TemplateGroupName.Contains(filter.GlobalSearch, StringComparison.OrdinalIgnoreCase) ||
                    tg.TemplateGroupCode.Contains(filter.GlobalSearch, StringComparison.OrdinalIgnoreCase) ||
                    (tg.TemplateGroupDescription != null && tg.TemplateGroupDescription.Contains(filter.GlobalSearch, StringComparison.OrdinalIgnoreCase))
                );
            }

            var filteredResults = templateGroups.ToList();
            var models = _mapper.Map<List<TemplateGroupModel>>(filteredResults);

            var result = new TPaging<TemplateGroupModel>
            {
                Items = models,
                TotalRecords = totalRecords,
                Pages = (int)Math.Ceiling((double)totalRecords / filter.PageSize),
                TotalRecordsPerPage = models.Count,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize
            };
            return new BaseResponse<TPaging<TemplateGroupModel>>
            {
                Success = true,
                Message = "Lấy danh sách nhóm template theo trang thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = result
            };
        }

    }
}