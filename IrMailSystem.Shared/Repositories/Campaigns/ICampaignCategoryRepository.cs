using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public interface ICampaignCategoryRepository : IGenericRepository<CampaignCategory>
    {
        Task<CampaignCategory?> GetByCodeAsync(string categoryCode);
        Task<bool> IsNameExistsAsync(string categoryName, int? excludeCategoryId = null);
    }
}