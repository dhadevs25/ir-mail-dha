using AutoMapper;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.MailContents;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.MailContents;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Repositories.Systems;
using Microsoft.Extensions.Logging;
using System.Net;

namespace IrMailSystem.Shared.Services.MailContents
{
    public interface IMailContentService
    {
        Task<BaseResponse<TPaging<MailContentModel>>> GetAllAsync(MailContentFilterModel filter);
        Task<BaseResponse<MailContentModel>> GetByIdAsync(int id);
        Task<BaseResponse<int>> CreateAsync(MailContentCreateModel model);
        Task<BaseResponse<bool>> UpdateAsync(MailContentUpdateModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<MailContentPreviewResult>> PreviewAsync(MailContentPreviewModel model);
        Task<BaseResponse<List<MailContentImageModel>>> GetImagesAsync(int contentId);
        Task<BaseResponse<bool>> AddImageAsync(int contentId, int fileId, int actorId);
        Task<BaseResponse<bool>> RemoveImageAsync(int contentId, int fileId, int actorId);
    }

    public class MailContentService : IMailContentService
    {
        private readonly IMailContentRepository _mailContentRepository;
        private readonly IMailContentImageRepository _mailContentImageRepository;
        private readonly IFileAttachmentRepository _fileAttachmentRepository;
        private readonly IMapper _mapper;

        public MailContentService(
            IMailContentRepository mailContentRepository,
            IMailContentImageRepository mailContentImageRepository,
            IFileAttachmentRepository fileAttachmentRepository,
            IMapper mapper)
        {
            _mailContentRepository = mailContentRepository;
            _mailContentImageRepository = mailContentImageRepository;
            _fileAttachmentRepository = fileAttachmentRepository;
            _mapper = mapper;
        }

        public async Task<BaseResponse<TPaging<MailContentModel>>> GetAllAsync(MailContentFilterModel filter)
        {
            var totalRecords = await _mailContentRepository.CountAsync();
            var result = await _mailContentRepository.GetPagedAsync(filter.PageIndex, filter.PageSize);
            var models = _mapper.Map<List<MailContentModel>>(result);

            return new BaseResponse<TPaging<MailContentModel>>
            {
                Success = true,
                Message = Messages.Common.Success,
                Data = new TPaging<MailContentModel>
                {
                    Items = models,
                    TotalRecords = totalRecords,
                    PageIndex = filter.PageIndex,
                    PageSize = filter.PageSize,
                    Pages = (int)Math.Ceiling((double)totalRecords / filter.PageSize)
                }
            };
        }

        public async Task<BaseResponse<MailContentModel>> GetByIdAsync(int id)
        {
            var entity = await _mailContentRepository.GetWithImagesAsync(id);
            if (entity == null)
                throw new NotFoundException("Mail content not found");

            var model = _mapper.Map<MailContentModel>(entity);
            return new BaseResponse<MailContentModel>
            {
                Success = true,
                Message = Messages.Common.Success,
                Data = model
            };
        }

        public async Task<BaseResponse<int>> CreateAsync(MailContentCreateModel model)
        {
            var entity = _mapper.Map<MailContent>(model);
            entity.CreatedAt = DateTime.UtcNow;
            entity.CreatedBy = model.ActorId;

            await _mailContentRepository.AddAsync(entity);
            await _mailContentRepository.SaveChangesAsync();

            SharedSerilog.Information("Created new mail content with id: {Id}", entity.Id);

            return new BaseResponse<int>
            {
                Success = true,
                Message = Messages.Common.Success,
                Data = entity.Id
            };

        }

        public async Task<BaseResponse<bool>> UpdateAsync(MailContentUpdateModel model)
        {
            var entity = await _mailContentRepository.GetByIdAsync(model.Id);
            if (entity == null)
                throw new NotFoundException("Mail content not found");

            // Update properties
            if (!string.IsNullOrEmpty(model.HtmlContent))
                entity.HtmlContent = model.HtmlContent;

            if (!string.IsNullOrEmpty(model.JsonContent))
                entity.JsonContent = model.JsonContent;

            if (!string.IsNullOrEmpty(model.RawContent))
                entity.RawContent = model.RawContent;

            if (model.TemplateId.HasValue)
                entity.TemplateId = model.TemplateId.Value;

            if (model.LayoutId.HasValue)
                entity.LayoutId = model.LayoutId.Value;

            // Campaign association removed from MailContent entity.
            // MailContent is now reusable across campaigns. If the caller provides a CampaignId,
            // it should instead set Campaign.ContentId when creating/updating a Campaign.

            entity.UpdatedAt = DateTime.UtcNow;
            entity.UpdatedBy = model.ActorId;

            await _mailContentRepository.UpdateAsync(entity);
            await _mailContentRepository.SaveChangesAsync();

            SharedSerilog.Information("Updated mail content with id: {Id}", entity.Id);

            return new BaseResponse<bool>
            {
                Success = true,
                Message = Messages.Common.Success,
                Data = true
            };
        }

        public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
        {
            var entity = await _mailContentRepository.GetByIdAsync(id);
            if (entity == null)
                throw new NotFoundException("Mail content not found");

            entity.IsDeleted = true;
            entity.DeletedAt = DateTime.UtcNow;
            entity.DeletedBy = actorId;

            await _mailContentRepository.UpdateAsync(entity);
            await _mailContentRepository.SaveChangesAsync();

            return new BaseResponse<bool>
            {
                Success = true,
                Message = Messages.Common.Success,
                Data = true
            };
        }

        public async Task<BaseResponse<MailContentPreviewResult>> PreviewAsync(MailContentPreviewModel model)
        {
            var entity = await _mailContentRepository.GetByIdAsync(model.MailContentId);
            if (entity == null)
                throw new NotFoundException("Mail content not found");

            var result = new MailContentPreviewResult
            {
                RenderedContent = entity.HtmlContent,
                ContentType = model.PreviewMode == "json" ? "application/json" : "text/html"
            };

            if (model.Variables != null && model.Variables.Any())
            {
                var content = model.PreviewMode == "json" ? entity.JsonContent : entity.HtmlContent;
                if (!string.IsNullOrEmpty(content))
                {
                    var usedVariables = new List<string>();
                    var missingVariables = new List<string>();

                    var variableMatches = System.Text.RegularExpressions.Regex.Matches(
                        content, @"\{\{\s*(\w+)\s*\}\}");

                    foreach (System.Text.RegularExpressions.Match match in variableMatches)
                    {
                        var variableName = match.Groups[1].Value;

                        if (model.Variables.ContainsKey(variableName))
                        {
                            var value = model.Variables[variableName]?.ToString() ?? "";
                            content = content.Replace(match.Value, value);
                            if (!usedVariables.Contains(variableName))
                                usedVariables.Add(variableName);
                        }
                        else
                        {
                            if (!missingVariables.Contains(variableName))
                                missingVariables.Add(variableName);
                        }
                    }

                    result.RenderedContent = content;
                    result.UsedVariables = usedVariables;
                    result.MissingVariables = missingVariables;
                }
            }

            return new BaseResponse<MailContentPreviewResult>
            {
                Success = true,
                Message = "Preview thành công",
                Data = result
            };
        }

        public async Task<BaseResponse<List<MailContentImageModel>>> GetImagesAsync(int contentId)
        {
            var images = await _mailContentImageRepository.GetByMailContentIdAsync(contentId);
            var models = _mapper.Map<List<MailContentImageModel>>(images);

            return new BaseResponse<List<MailContentImageModel>>
            {
                Success = true,
                Message = Messages.Common.Success,
                Data = models
            };
        }


        public async Task<BaseResponse<bool>> AddImageAsync(int contentId, int fileId, int actorId)
        {
            var contentExists = await _mailContentRepository.ExistsAsync(contentId);
            if (!contentExists)
                throw new NotFoundException("Mail content không tồn tại");

            var fileExists = await _fileAttachmentRepository.ExistsAsync(fileId);
            if (!fileExists)
                throw new NotFoundException("File không tồn tại");

            var image = new MailContentImage
            {
                ContentId = contentId,
                FileId = fileId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = actorId
            };

            await _mailContentImageRepository.AddAsync(image);
            await _mailContentImageRepository.SaveChangesAsync();

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Thêm image thành công",
                Data = true
            };
        }

        public async Task<BaseResponse<bool>> RemoveImageAsync(int contentId, int fileId, int actorId)
        {
            var images = await _mailContentImageRepository.GetByMailContentIdAsync(contentId);
            var image = images.FirstOrDefault(x => x.FileId == fileId && !x.IsDeleted);

            if (image == null)
                throw new NotFoundException("Image không tồn tại trong mail content");

            image.IsDeleted = true;
            image.DeletedAt = DateTime.UtcNow;
            image.DeletedBy = actorId;

            await _mailContentImageRepository.UpdateAsync(image);
            await _mailContentImageRepository.SaveChangesAsync();

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Xóa image thành công",
                Data = true
            };
        }
    }
}