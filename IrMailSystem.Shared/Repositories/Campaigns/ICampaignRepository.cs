using IrMailSystem.Shared.Entities.Campaigns;
using System.Linq.Expressions;

namespace IrMailSystem.Shared.Repositories
{
    public interface ICampaignRepository : IGenericRepository<Campaign>
    {
        // Campaign queries
        Task<Campaign?> GetByCodeAsync(string campaignCode);
        Task<List<Campaign>> GetByCategoryAsync(int categoryId);
        Task<List<Campaign>> GetScheduledCampaignsAsync();
        Task<bool> IsNameExistsAsync(string campaignName, int? excludeCampaignId = null);

        // Details
        Task<Campaign?> GetByIdWithDetailsAsync(int id);

        // Paging with search
        Task<(List<Campaign> Items, int TotalCount)> GetPagedWithSearchAsync(int page, int pageSize, string? searchTerm = null);
    }
}
