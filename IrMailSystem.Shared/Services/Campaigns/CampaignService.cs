using AutoMapper;
using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Models;

namespace IrMailSystem.Shared.Services.Campaigns;


public interface ICampaignService
{
    Task<CampaignResponse> CreateAsync(CampaignCreateRequest request);
    Task<CampaignResponse> UpdateAsync(CampaignUpdateRequest request);
    Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
    Task<CampaignResponse?> GetByIdAsync(int id);
    Task<(List<CampaignResponse> Items, int Total)> GetPagedAsync(int page, int pageSize, string? search);
    Task<CampaignResponse?> GetByCodeAsync(string campaignCode);
    Task<List<CampaignResponse>> GetScheduledCampaignsAsync();
}
public class CampaignService : ICampaignService
{
    private readonly ICampaignRepository _campaignRepo;
    private readonly ICampaignExecutionRepository _executionRepo;
    private readonly ICampaignExecutionDetailRepository _detailRepo;
    private readonly ICampaignAttachmentRepository _attachmentRepo;
    private readonly IRecipientConfigRepository _recipientConfigRepo;
    private readonly IMapper _mapper;

    public CampaignService(
        ICampaignRepository campaignRepo,
        ICampaignExecutionRepository executionRepo,
        ICampaignExecutionDetailRepository detailRepo,
        ICampaignAttachmentRepository attachmentRepo,
        IRecipientConfigRepository recipientConfigRepo,
        IMapper mapper)
    {
        _campaignRepo = campaignRepo;
        _executionRepo = executionRepo;
        _detailRepo = detailRepo;
        _attachmentRepo = attachmentRepo;
        _recipientConfigRepo = recipientConfigRepo;
        _mapper = mapper;
    }

    public async Task<CampaignResponse> CreateAsync(CampaignCreateRequest request)
    {
        // validate name uniqueness
        if (await _campaignRepo.IsNameExistsAsync(request.CampaignName))
            throw new ConflictException("Campaign name already exists");
        // If no ToConfigId provided, try to pick a default base recipient config
        if (!request.ToConfigId.HasValue || request.ToConfigId.Value <= 0)
        {
            var baseConfigs = await _recipientConfigRepo.GetBaseConfigsAsync();
            var defaultConfig = baseConfigs?.FirstOrDefault();
            if (defaultConfig == null)
                throw new DomainValidationException("No recipient config available. Please create a recipient config first or provide ToConfigId.");

            request.ToConfigId = defaultConfig.Id;
        }

        // validate referenced recipient configs exist when provided
        if (!await _recipientConfigRepo.ExistsAsync(request.ToConfigId.Value))
            throw new NotFoundException($"ToConfigId {request.ToConfigId.Value} not found");

        if (request.CcConfigId.HasValue && request.CcConfigId.Value > 0 && !await _recipientConfigRepo.ExistsAsync(request.CcConfigId.Value))
            throw new NotFoundException($"CcConfigId {request.CcConfigId.Value} not found");

        if (request.BccConfigId.HasValue && request.BccConfigId.Value > 0 && !await _recipientConfigRepo.ExistsAsync(request.BccConfigId.Value))
            throw new NotFoundException($"BccConfigId {request.BccConfigId.Value} not found");

        var entity = _mapper.Map<Campaign>(request);
        await _campaignRepo.AddAsync(entity);
        await _campaignRepo.SaveChangesAsync();

        return _mapper.Map<CampaignResponse>(entity);
    }

    public async Task<CampaignResponse> UpdateAsync(CampaignUpdateRequest request)
    {
        if (!request.Id.HasValue || request.Id.Value <= 0)
            throw new DomainValidationException("Id is required");

        var id = request.Id.Value;

        var existing = await _campaignRepo.GetByIdWithDetailsAsync(id);
        if (existing == null) throw new NotFoundException("Campaign not found");

        if (await _campaignRepo.IsNameExistsAsync(request.CampaignName, id))
            throw new ConflictException("Campaign name already exists");
        // validate referenced recipient configs exist only when provided
        if (request.ToConfigId.HasValue && !await _recipientConfigRepo.ExistsAsync(request.ToConfigId.Value))
            throw new NotFoundException($"ToConfigId {request.ToConfigId.Value} not found");

        if (request.CcConfigId.HasValue && request.CcConfigId.Value > 0 && !await _recipientConfigRepo.ExistsAsync(request.CcConfigId.Value))
            throw new NotFoundException($"CcConfigId {request.CcConfigId.Value} not found");

        if (request.BccConfigId.HasValue && request.BccConfigId.Value > 0 && !await _recipientConfigRepo.ExistsAsync(request.BccConfigId.Value))
            throw new NotFoundException($"BccConfigId {request.BccConfigId.Value} not found");

        _mapper.Map(request, existing);
        await _campaignRepo.UpdateAsync(existing);
        await _campaignRepo.SaveChangesAsync();

        return _mapper.Map<CampaignResponse>(existing);
    }

    public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
    {
        var resp = new BaseResponse<bool>();
        var existing = await _campaignRepo.GetByIdAsync(id);
        if (existing == null)
        {
            resp.Success = false;
            resp.Code = 404;
            resp.Message = "Not found";
            resp.MessageCode = Constants.MessageCodes.Common.NotFound;
            resp.Data = false;
            return resp;
        }

        // Use soft-delete to avoid breaking FK constraints from related entities (executions, etc.)
        await _campaignRepo.SoftDeleteAsync(id, actorId);
        await _campaignRepo.SaveChangesAsync();

        resp.Data = true;
        resp.Message = "Deleted";
        resp.MessageCode = Constants.MessageCodes.Common.DeleteSuccess;
        return resp;
    }

    public async Task<CampaignResponse?> GetByIdAsync(int id)
    {
        var c = await _campaignRepo.GetByIdWithDetailsAsync(id);
        return c == null ? null : _mapper.Map<CampaignResponse>(c);
    }

    public async Task<(List<CampaignResponse> Items, int Total)> GetPagedAsync(int page, int pageSize, string? search)
    {
        var (items, total) = await _campaignRepo.GetPagedWithSearchAsync(page, pageSize, search);
        var mapped = items.Select(i => _mapper.Map<CampaignResponse>(i)).ToList();
        return (mapped, total);
    }

    public async Task<CampaignResponse?> GetByCodeAsync(string campaignCode)
    {
        var c = await _campaignRepo.GetByCodeAsync(campaignCode);
        return c == null ? null : _mapper.Map<CampaignResponse>(c);
    }

    public async Task<List<CampaignResponse>> GetScheduledCampaignsAsync()
    {
        var list = await _campaignRepo.GetScheduledCampaignsAsync();
        return list.Select(i => _mapper.Map<CampaignResponse>(i)).ToList();
    }
}
