using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public class CampaignCategoryRepository : GenericRepository<CampaignCategory>, ICampaignCategoryRepository
    {
        public CampaignCategoryRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<CampaignCategory?> GetByCodeAsync(string categoryCode)
        {
            return await _dbSet.FirstOrDefaultAsync(c => c.CategoryCode == categoryCode);
        }

        public async Task<bool> IsNameExistsAsync(string categoryName, int? excludeCategoryId = null)
        {
            var query = _dbSet.Where(c => c.CategoryName.ToLower() == categoryName.ToLower());
            
            if (excludeCategoryId.HasValue)
            {
                query = query.Where(c => c.Id != excludeCategoryId.Value);
            }
            
            return await query.AnyAsync();
        }
    }
}