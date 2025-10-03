using IrMailSystem.Shared.Exceptions;
using System.Net;
using AutoMapper;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.MailContents;
using IrMailSystem.Shared.Entities.Templates;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Templates;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Repositories.Templates;
using IrMailSystem.Shared.Extensions;

namespace IrMailSystem.Shared.Services.Templates
{
    public interface ITemplateService
    {
        Task<BaseResponse<int>> CreateAsync(TemplateCreateModel model);
        Task<BaseResponse<bool>> UpdateAsync(TemplateUpdateModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<TemplateModel?>> GetByIdAsync(int id);
        Task<BaseResponse<TemplateModel?>> GetByCodeAsync(string templateCode);
        Task<BaseResponse<TPaging<TemplateModel>>> GetAllAsync(TemplateFilterModel? filter);
        Task<BaseResponse<List<TemplateModel>>> GetByGroupIdAsync(int templateGroupId);
        Task<BaseResponse<TemplatePreviewResult>> PreviewAsync(TemplatePreviewModel model);
        Task<BaseResponse<List<string>>> GetVariablesAsync(int id);
        Task<BaseResponse<int>> CopyAsync(int sourceTemplateId, string newName, int actorId);
    }

    public class TemplateService : ITemplateService
    {
        private readonly ITemplateRepository _templateRepository;
        private readonly ITemplateGroupRepository _templateGroupRepository;
        private readonly IMailContentRepository _mailContentRepository;
        private readonly IMapper _mapper;

        public TemplateService(
            ITemplateRepository templateRepository,
            ITemplateGroupRepository templateGroupRepository,
            IMailContentRepository mailContentRepository,
            IMapper mapper)
        {
            _templateRepository = templateRepository ?? throw new ArgumentNullException(nameof(templateRepository));
            _templateGroupRepository = templateGroupRepository ?? throw new ArgumentNullException(nameof(templateGroupRepository));
            _mailContentRepository = mailContentRepository ?? throw new ArgumentNullException(nameof(mailContentRepository));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<BaseResponse<int>> CreateAsync(TemplateCreateModel model)
        {

            var nameExists = await _templateRepository.IsNameExistsAsync(model.TemplateName);
            if (nameExists)
            {
                throw new ConflictException("Tên template đã tồn tại");
            }

            if (model.TemplateGroupId.HasValue)
            {
                var templateGroup = await _templateGroupRepository.GetByIdAsync(model.TemplateGroupId.Value);
                if (templateGroup == null)
                {
                    throw new NotFoundException("Nhóm template không tồn tại");
                }
            }

            var template = new Template
            {
                TemplateName = model.TemplateName,
                TemplateGroupId = model.TemplateGroupId,
                CreatedBy = model.ActorId,
                CreatedAt = DateTime.UtcNow
            };

            if (!string.IsNullOrEmpty(model.HtmlContent))
            {
                var mailContent = new MailContent
                {
                    HtmlContent = model.HtmlContent,
                    JsonContent = model.JsonContent ?? string.Empty,
                    CreatedBy = model.ActorId,
                    CreatedAt = DateTime.UtcNow
                };

                mailContent = await _mailContentRepository.AddAsync(mailContent);
                await _mailContentRepository.SaveChangesAsync();

                template.ContentId = mailContent.Id;
            }

            template = await _templateRepository.AddAsync(template);
            await _templateRepository.SaveChangesAsync();

            SharedSerilog.Information($"Template created: {template.Id} by {model.ActorId}");

            return new BaseResponse<int>
            {
                Success = true,
                Message = "Tạo template thành công",
                MessageCode = MessageCodes.Common.CreateSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = template.Id
            };
        }

        public async Task<BaseResponse<bool>> UpdateAsync(TemplateUpdateModel model)
        {

            if (model.Id <= 0)
            {
                throw new DomainValidationException("ID template không hợp lệ");
            }

            var template = await _templateRepository.GetByIdAsync(model.Id);
            if (template == null)
            {
                throw new NotFoundException("Không tìm thấy template");
            }

            if (!string.IsNullOrEmpty(model.TemplateName))
            {
                var nameExists = await _templateRepository.IsNameExistsAsync(model.TemplateName, model.Id);
                if (nameExists)
                {
                    throw new ConflictException("Tên template đã tồn tại");
                }
            }

            if (model.TemplateGroupId.HasValue)
            {
                var templateGroup = await _templateGroupRepository.GetByIdAsync(model.TemplateGroupId.Value);
                if (templateGroup == null)
                {
                    throw new NotFoundException("Template group not found");
                }
            }

            if (!string.IsNullOrEmpty(model.TemplateName))
            {
                template.TemplateName = model.TemplateName;
            }

            if (model.TemplateGroupId.HasValue)
            {
                template.TemplateGroupId = model.TemplateGroupId;
            }

            if (!string.IsNullOrEmpty(model.HtmlContent) || !string.IsNullOrEmpty(model.JsonContent))
            {
                if (template.ContentId.HasValue)
                {
                    var mailContent = await _mailContentRepository.GetByIdAsync(template.ContentId.Value);
                    if (mailContent != null)
                    {
                        if (!string.IsNullOrEmpty(model.HtmlContent))
                            mailContent.HtmlContent = model.HtmlContent;

                        if (model.JsonContent != null)
                            mailContent.JsonContent = model.JsonContent;

                        mailContent.UpdatedBy = model.ActorId;
                        mailContent.UpdatedAt = DateTime.UtcNow;

                        await _mailContentRepository.UpdateAsync(mailContent);
                        await _mailContentRepository.SaveChangesAsync();
                    }
                }
                else
                {
                    var newMailContent = new MailContent
                    {
                        HtmlContent = model.HtmlContent ?? string.Empty,
                        JsonContent = model.JsonContent ?? string.Empty,
                        CreatedBy = model.ActorId,
                        CreatedAt = DateTime.UtcNow
                    };

                    newMailContent = await _mailContentRepository.AddAsync(newMailContent);
                    await _mailContentRepository.SaveChangesAsync();
                    template.ContentId = newMailContent.Id;
                }
            }

            template.UpdatedBy = model.ActorId;
            template.UpdatedAt = DateTime.UtcNow;

            await _templateRepository.UpdateAsync(template);
            await _templateRepository.SaveChangesAsync();

            SharedSerilog.Information($"Template updated: {model.Id} by {model.ActorId}");

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Cập nhật template thành công",
                MessageCode = MessageCodes.Common.UpdateSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = true
            };
        }

        public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
        {

            var template = await _templateRepository.GetByIdAsync(id);
            if (template == null)
            {
                throw new NotFoundException("Không tìm thấy template");
            }

            template.IsDeleted = true;
            template.UpdatedBy = actorId;
            template.UpdatedAt = DateTime.UtcNow;

            await _templateRepository.UpdateAsync(template);
            await _templateRepository.SaveChangesAsync();

            SharedSerilog.Information($"Template deleted: {id} by {actorId}");

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Xóa template thành công",
                MessageCode = MessageCodes.Common.DeleteSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = true
            };
        }

        public async Task<BaseResponse<TemplateModel?>> GetByIdAsync(int id)
        {

            var template = await _templateRepository.GetByIdAsync(id);
            if (template == null)
            {
                throw new NotFoundException("Không tìm thấy template");
            }

            var content = template.ContentId.HasValue
                ? await _mailContentRepository.GetByIdAsync(template.ContentId.Value)
                : null;

            var model = _mapper.Map<TemplateModel>(template);

            model.HtmlContent = content?.HtmlContent;
            model.JsonContent = content?.JsonContent;

            return new BaseResponse<TemplateModel?>
            {
                Success = true,
                Message = "Lấy thông tin template thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = model
            };
        }

        public async Task<BaseResponse<TemplateModel?>> GetByCodeAsync(string templateCode)
        {

            var template = await _templateRepository.GetByCodeAsync(templateCode);
            if (template == null)
            {
                throw new NotFoundException("Không tìm thấy template");
            }

            var model = _mapper.Map<TemplateModel>(template);

            return new BaseResponse<TemplateModel?>
            {
                Success = true,
                Message = "Lấy thông tin template thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = model
            };
        }

        public async Task<BaseResponse<TPaging<TemplateModel>>> GetAllAsync(TemplateFilterModel? filter)
        {

            filter ??= new TemplateFilterModel();

            if (filter.PageIndex <= 0) filter.PageIndex = 1;
            if (filter.PageSize <= 0) filter.PageSize = 10;

            var allTemplates = await _templateRepository.GetAllAsync();
            var templates = allTemplates.AsQueryable();

            if (!string.IsNullOrEmpty(filter.TemplateName))
            {
                templates = templates.Where(t => t.TemplateName.Contains(filter.TemplateName, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(filter.TemplateCode))
            {
                templates = templates.Where(t => t.TemplateCode.Contains(filter.TemplateCode, StringComparison.OrdinalIgnoreCase));
            }

            if (filter.TemplateGroupId.HasValue)
            {
                templates = templates.Where(t => t.TemplateGroupId == filter.TemplateGroupId.Value);
            }

            var totalItems = templates.Count();
            var pagedTemplates = templates
                .Skip((filter.PageIndex - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToList();

            var models = _mapper.Map<List<TemplateModel>>(pagedTemplates);
            foreach (var m in models)
            {
                if (m.ContentId.HasValue)
                {
                    var content = await _mailContentRepository.GetByIdAsync(m.ContentId.Value);
                    m.HtmlContent = content?.HtmlContent;
                    m.JsonContent = content?.JsonContent;
                }
            }

            var result = new TPaging<TemplateModel>
            {
                Items = models,
                TotalRecords = totalItems,
                Pages = (int)Math.Ceiling((double)totalItems / filter.PageSize),
                TotalRecordsPerPage = filter.PageSize,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize
            };

            return new BaseResponse<TPaging<TemplateModel>>
            {
                Success = true,
                Message = "Lấy danh sách template thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = result
            };
        }

        public async Task<BaseResponse<List<TemplateModel>>> GetByGroupIdAsync(int templateGroupId)
        {

            var templates = await _templateRepository.GetByGroupIdAsync(templateGroupId);
            var models = _mapper.Map<List<TemplateModel>>(templates);

            return new BaseResponse<List<TemplateModel>>
            {
                Success = true,
                Message = "Lấy danh sách template theo nhóm thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = models
            };
        }

        public async Task<BaseResponse<List<string>>> GetVariablesAsync(int id)
        {
            var template = await _templateRepository.GetByIdAsync(id);
            if (template == null)
                throw new NotFoundException("Template không tồn tại");

            var content = template.ContentId.HasValue
                ? await _mailContentRepository.GetByIdAsync(template.ContentId.Value)
                : null;

            var variables = new List<string>();
            if (!string.IsNullOrEmpty(content?.HtmlContent))
            {
                var variableMatches = System.Text.RegularExpressions.Regex.Matches(
                    content.HtmlContent, @"\{\{\s*(\w+)\s*\}\}");

                variables = variableMatches
                    .Cast<System.Text.RegularExpressions.Match>()
                    .Select(m => m.Groups[1].Value)
                    .Distinct()
                    .OrderBy(v => v)
                    .ToList();
            }

            return new BaseResponse<List<string>> { Success = true, Message = "Lấy danh sách variables thành công", Data = variables };
        }

        public async Task<BaseResponse<int>> CopyAsync(int sourceTemplateId, string newName, int actorId)
        {
            var sourceTemplate = await _templateRepository.GetByIdAsync(sourceTemplateId);
            if (sourceTemplate == null)
                throw new NotFoundException("Template nguồn không tồn tại");

            var copyModel = new TemplateCreateModel
            {
                TemplateName = newName,
                TemplateGroupId = sourceTemplate.TemplateGroupId,
                HtmlContent = sourceTemplate.ContentId.HasValue ? (await _mailContentRepository.GetByIdAsync(sourceTemplate.ContentId.Value))?.HtmlContent ?? string.Empty : string.Empty,
                JsonContent = sourceTemplate.ContentId.HasValue ? (await _mailContentRepository.GetByIdAsync(sourceTemplate.ContentId.Value))?.JsonContent : null,
                ActorId = actorId
            };

            var createResult = await CreateAsync(copyModel);
            SharedSerilog.Information($"Template copied: {sourceTemplateId} -> {createResult.Data} by {actorId}");
            return new BaseResponse<int> { Success = true, Message = "Copy template thành công", Data = createResult.Data };
        }

        public async Task<BaseResponse<TemplatePreviewResult>> PreviewAsync(TemplatePreviewModel model)
        {
            var template = await _templateRepository.GetByIdAsync(model.TemplateId);
            if (template == null)
            {
                throw new NotFoundException("Template không tồn tại");
            }
            var content = template.ContentId.HasValue
                ? await _mailContentRepository.GetByIdAsync(template.ContentId.Value)
                : null;

            var templateHtml = content?.HtmlContent ?? string.Empty;

            var previewResult = new TemplatePreviewResult
            {
                RenderedContent = templateHtml,
                ContentType = "text/html",
                UsedVariables = new List<string>(),
                MissingVariables = new List<string>()
            };

            if (!string.IsNullOrEmpty(templateHtml) && model.Variables != null)
            {
                string renderedContent = templateHtml;
                var usedVariables = new List<string>();
                var missingVariables = new List<string>();

                var variableMatches = System.Text.RegularExpressions.Regex.Matches(
                    templateHtml, @"\{\{\s*(\w+)\s*\}\}");

                foreach (System.Text.RegularExpressions.Match match in variableMatches)
                {
                    var variableName = match.Groups[1].Value;

                    if (model.Variables.ContainsKey(variableName))
                    {
                        var value = model.Variables[variableName]?.ToString() ?? string.Empty;
                        renderedContent = renderedContent.Replace(match.Value, value);
                        if (!usedVariables.Contains(variableName))
                            usedVariables.Add(variableName);
                    }
                    else
                    {
                        if (!missingVariables.Contains(variableName))
                            missingVariables.Add(variableName);
                    }
                }

                previewResult.RenderedContent = renderedContent;
                previewResult.UsedVariables = usedVariables;
                previewResult.MissingVariables = missingVariables;
            }

            return new BaseResponse<TemplatePreviewResult>
            {
                Success = true,
                Message = "Preview template thành công",
                Data = previewResult
            };
        }
    }
}