using AutoMapper;
using IrMailSystem.Shared.Models.Campaigns;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Exceptions;

namespace IrMailSystem.Shared.Services.Campaigns;

public interface ICampaignCategoryService
{
    Task<BaseResponse<CampaignCategoryResponse>> CreateAsync(CampaignCategoryCreateRequest request);
    Task<BaseResponse<CampaignCategoryResponse>> UpdateAsync(CampaignCategoryUpdateRequest request);
    Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
    Task<BaseResponse<CampaignCategoryResponse>> GetByIdAsync(int id);
    Task<BaseResponse<List<CampaignCategoryResponse>>> GetAllAsync();
    Task<BaseResponse<TPaging<CampaignCategoryResponse>>> GetPagingAsync(CampaignCategoryFilter filter);
    Task<BaseResponse<CampaignCategoryResponse>> GetByCodeAsync(string code);
}
public class CampaignCategoryService : ICampaignCategoryService
{
    private readonly ICampaignCategoryRepository _repo;
    private readonly IMapper _mapper;

    public CampaignCategoryService(ICampaignCategoryRepository repo, IMapper mapper)
    {
        _repo = repo;
        _mapper = mapper;
    }

    public async Task<BaseResponse<CampaignCategoryResponse>> CreateAsync(CampaignCategoryCreateRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CategoryName))
            throw new DomainValidationException("Category name is required");

        var exists = await _repo.IsNameExistsAsync(request.CategoryName);
        if (exists)
            throw new ConflictException("Category name already exists");

        var entity = _mapper.Map<Entities.Campaigns.CampaignCategory>(request);
        await _repo.AddAsync(entity);
        await _repo.SaveChangesAsync();

        return new BaseResponse<CampaignCategoryResponse>
        {
            Success = true,
            Data = _mapper.Map<CampaignCategoryResponse>(entity),
            Message = "Created"
        };
    }

    public async Task<BaseResponse<CampaignCategoryResponse>> UpdateAsync(CampaignCategoryUpdateRequest request)
    {
        // ensure Id is provided
        if (!request.Id.HasValue || request.Id.Value <= 0)
            throw new DomainValidationException("Id is required");

        var id = request.Id.Value;

        var existing = await _repo.GetByIdAsync(id);
        if (existing == null)
            throw new NotFoundException("Not found");

        var nameExists = await _repo.IsNameExistsAsync(request.CategoryName, id);
        if (nameExists)
            throw new ConflictException("Category name already exists");

        _mapper.Map(request, existing);
        await _repo.UpdateAsync(existing);
        await _repo.SaveChangesAsync();

        return new BaseResponse<CampaignCategoryResponse>
        {
            Success = true,
            Data = _mapper.Map<CampaignCategoryResponse>(existing),
            Message = "Updated"
        };
    }

    public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
    {
        var existing = await _repo.GetByIdAsync(id);
        if (existing == null) throw new NotFoundException("Not found");

        // Use soft-delete to avoid foreign key constraint failure when campaigns reference this category
        await _repo.SoftDeleteAsync(existing.Id, actorId);
        await _repo.SaveChangesAsync();
        return new BaseResponse<bool>
        {
            Success = true,
            Data = true,
            Message = "Deleted"
        };
    }

    public async Task<BaseResponse<CampaignCategoryResponse>> GetByIdAsync(int id)
    {
        var entity = await _repo.GetByIdAsync(id);
        if (entity == null) throw new NotFoundException("Not found");
        return new BaseResponse<CampaignCategoryResponse>
        {
            Success = true,
            Data = _mapper.Map<CampaignCategoryResponse>(entity)
        };
    }

    public async Task<BaseResponse<List<CampaignCategoryResponse>>> GetAllAsync()
    {
        var resp = new BaseResponse<List<CampaignCategoryResponse>>();
        var list = await _repo.GetAllAsync();
        resp.Data = _mapper.Map<List<CampaignCategoryResponse>>(list);
        return resp;
    }

    public async Task<BaseResponse<TPaging<CampaignCategoryResponse>>> GetPagingAsync(Models.Campaigns.CampaignCategoryFilter filter)
    {
        var resp = new BaseResponse<TPaging<CampaignCategoryResponse>>();

        // Build predicate from filter (only global search for now)
        System.Linq.Expressions.Expression<Func<Entities.Campaigns.CampaignCategory, bool>>? predicate = null;
        if (!string.IsNullOrWhiteSpace(filter?.GlobalSearch))
        {
            var gs = filter.GlobalSearch;
            predicate = c => (c.CategoryName != null && c.CategoryName.Contains(gs)) || (c.CategoryCode != null && c.CategoryCode.Contains(gs));
        }

        var pageIndex = filter?.PageIndex ?? 1;
        var pageSize = filter?.PageSize ?? 20;

        // Normalize values to avoid negative offset or division by zero
        if (pageIndex <= 0) pageIndex = 1;
        if (pageSize <= 0) pageSize = 1;

        var totalRecords = predicate != null ? await _repo.CountAsync(predicate) : await _repo.CountAsync();
        var items = await _repo.GetPagedAsync(pageIndex, pageSize, predicate);

        var totalPages = pageSize > 0 ? (int)Math.Ceiling((double)totalRecords / pageSize) : 1;

        resp.Data = new TPaging<CampaignCategoryResponse>
        {
            Items = _mapper.Map<List<CampaignCategoryResponse>>(items),
            TotalRecords = totalRecords,
            Pages = totalPages,
            TotalRecordsPerPage = items.Count,
            PageIndex = pageIndex,
            PageSize = pageSize
        };

        return resp;
    }

    public async Task<BaseResponse<CampaignCategoryResponse>> GetByCodeAsync(string code)
    {
        var entity = await _repo.GetByCodeAsync(code);
        if (entity == null) throw new NotFoundException("Not found");
        return new BaseResponse<CampaignCategoryResponse>
        {
            Success = true,
            Data = _mapper.Map<CampaignCategoryResponse>(entity)
        };
    }
}
