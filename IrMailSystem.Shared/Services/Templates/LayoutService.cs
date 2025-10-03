using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Templates;
using IrMailSystem.Shared.Repositories.Templates;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Entities.Templates;
using IrMailSystem.Shared.Entities.MailContents;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Extensions;
using AutoMapper;
using System.Net;

namespace IrMailSystem.Shared.Services.Templates
{
    public interface ILayoutService
    {
        Task<BaseResponse<int>> CreateAsync(LayoutCreateModel model);
        Task<BaseResponse<bool>> UpdateAsync(LayoutUpdateModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<LayoutModel?>> GetByIdAsync(int id);
        Task<BaseResponse<List<LayoutModel>>> GetAllAsync();
    }

    public class LayoutService : ILayoutService
    {
        private readonly ILayoutRepository _layoutRepository;
        private readonly IMailContentRepository _mailContentRepository;
        private readonly IMapper _mapper;

        public LayoutService(
            ILayoutRepository layoutRepository,
            IMailContentRepository mailContentRepository,
            IMapper mapper)
        {
            _layoutRepository = layoutRepository;
            _mailContentRepository = mailContentRepository;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<BaseResponse<int>> CreateAsync(LayoutCreateModel model)
        {
            // Validate name uniqueness
            var nameExists = await _layoutRepository.IsNameExistsAsync(model.LayoutName, null);
            if (nameExists)
            {
                throw new ConflictException("Tên layout đã tồn tại");
            }

            // Create new layout
            var layout = new Layout
            {
                LayoutName = model.LayoutName,
                CreatedBy = model.ActorId,
                CreatedAt = DateTime.UtcNow
            };
            if (!string.IsNullOrEmpty(model.HtmlContent) || !string.IsNullOrEmpty(model.JsonContent))
            {
                // Create MailContent for HtmlContent
                var mailContent = new MailContent
                {
                    HtmlContent = model.HtmlContent ?? "",
                    JsonContent = model.JsonContent ?? "",
                    CreatedBy = model.ActorId,
                    CreatedAt = DateTime.UtcNow
                };
                mailContent = await _mailContentRepository.AddAsync(mailContent);
                await _mailContentRepository.SaveChangesAsync();
                layout.ContentId = mailContent?.Id ?? null;
            }

            layout = await _layoutRepository.AddAsync(layout);
            await _layoutRepository.SaveChangesAsync();
            SharedSerilog.Information($"Layout created: {layout.Id} by {model.ActorId}");

            return new BaseResponse<int>
            {
                Success = true,
                Message = "Tạo layout thành công",
                MessageCode = MessageCodes.Common.Success,
                Code = (int)HttpStatusCode.OK,
                Data = layout.Id
            };
        }

        public async Task<BaseResponse<bool>> UpdateAsync(LayoutUpdateModel model)
        {
            // Find existing layout
            var layout = await _layoutRepository.GetByIdAsync(model.Id);
            if (layout == null)
            {
                throw new NotFoundException("Không tìm thấy layout");
            }

            // Validate name uniqueness if name changed
            if (!string.IsNullOrEmpty(model.LayoutName) &&
                model.LayoutName != layout.LayoutName)
            {
                var nameExists = await _layoutRepository.IsNameExistsAsync(model.LayoutName, model.Id);
                if (nameExists)
                {
                    throw new ConflictException("Tên layout đã tồn tại");
                }
            }

            // Update properties
            if (!string.IsNullOrEmpty(model.LayoutName))
                layout.LayoutName = model.LayoutName;

            // Update HtmlContent if provided
            if (!string.IsNullOrEmpty(model.HtmlContent) || !string.IsNullOrEmpty(model.JsonContent))
            {
                if (layout.ContentId.HasValue)
                {
                    // Update existing MailContent
                    var mailContent = await _mailContentRepository.GetByIdAsync(layout.ContentId.Value);
                    if (mailContent != null)
                    {
                        mailContent.HtmlContent = model.HtmlContent ?? "";
                        mailContent.JsonContent = model.JsonContent ?? "";
                        mailContent.UpdatedBy = model.ActorId;
                        mailContent.UpdatedAt = DateTime.UtcNow;
                        await _mailContentRepository.UpdateAsync(mailContent);
                        await _mailContentRepository.SaveChangesAsync();
                    }
                }
                else
                {
                    // Create new MailContent
                    var newMailContent = new MailContent
                    {
                        HtmlContent = model.HtmlContent ?? "",
                        JsonContent = model.JsonContent ?? "",
                        CreatedBy = model.ActorId,
                        CreatedAt = DateTime.UtcNow
                    };
                    newMailContent = await _mailContentRepository.AddAsync(newMailContent);
                    await _mailContentRepository.SaveChangesAsync();
                    layout.ContentId = newMailContent.Id;
                }
            }

            layout.UpdatedBy = model.ActorId;
            layout.UpdatedAt = DateTime.UtcNow;

            await _layoutRepository.UpdateAsync(layout);
            await _layoutRepository.SaveChangesAsync();
            SharedSerilog.Information($"Layout updated: {model.Id} by {model.ActorId}");

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Cập nhật layout thành công",
                MessageCode = MessageCodes.Common.Success,
                Code = (int)HttpStatusCode.OK,
                Data = true
            };
        }

        public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
        {
            var layout = await _layoutRepository.GetByIdAsync(id);
            if (layout == null)
            {
                throw new NotFoundException("Không tìm thấy layout");
            }

            // Soft delete
            layout.IsDeleted = true;
            layout.UpdatedBy = actorId;
            layout.UpdatedAt = DateTime.UtcNow;

            await _layoutRepository.UpdateAsync(layout);
            await _layoutRepository.SaveChangesAsync();
            SharedSerilog.Information($"Layout deleted: {id} by {actorId}");

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Xóa layout thành công",
                MessageCode = MessageCodes.Common.DeleteSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = true
            };
        }

        public async Task<BaseResponse<LayoutModel?>> GetByIdAsync(int id)
        {
            var layout = await _layoutRepository.GetByIdAsync(id);
            if (layout == null)
                throw new NotFoundException("Không tìm thấy layout");

            var model = _mapper.Map<LayoutModel>(layout);
            if (layout.ContentId.HasValue)
            {
                var mailContent = await _mailContentRepository.GetByIdAsync(layout.ContentId.Value);
                if (mailContent != null)
                {
                    model.JsonContent = mailContent.JsonContent;
                    model.HtmlContent = mailContent.HtmlContent;
                }
            }

            return new BaseResponse<LayoutModel?>
            {
                Success = true,
                Message = "Lấy thông tin layout thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = model
            };
        }

        public async Task<BaseResponse<List<LayoutModel>>> GetAllAsync()
        {
            var layouts = await _layoutRepository.GetAllAsync();
            var models = _mapper.Map<List<LayoutModel>>(layouts);

            // Populate HtmlContent for items that have ContentId
            foreach (var m in models)
            {
                if (m.ContentId.HasValue)
                {
                    var content = await _mailContentRepository.GetByIdAsync(m.ContentId.Value);
                    m.JsonContent = content?.JsonContent;
                    m.HtmlContent = content?.HtmlContent;
                }
            }

            return new BaseResponse<List<LayoutModel>>
            {
                Success = true,
                Message = "Lấy danh sách layout thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = models
            };
        }

        // Mapping handled by AutoMapper; HtmlContent populated where needed.
    }
}