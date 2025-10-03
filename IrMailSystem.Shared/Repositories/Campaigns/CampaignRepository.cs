using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public class CampaignRepository : GenericRepository<Campaign>, ICampaignRepository
    {
        public CampaignRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<Campaign?> GetByCodeAsync(string campaignCode)
        {
            return await _dbSet
                .Include(c => c.CampaignCategory)
                .Include(c => c.MailContent)
                .Include(c => c.ToConfig)
                .Include(c => c.CcConfig)
                .Include(c => c.BccConfig)
                .FirstOrDefaultAsync(c => c.CampaignCode == campaignCode);
        }

        public async Task<List<Campaign>> GetByCategoryAsync(int categoryId)
        {
            return await _dbSet
                .Include(c => c.CampaignCategory)
                .Where(c => c.CampaignCategoryId == categoryId)
                .ToListAsync();
        }

        public async Task<List<Campaign>> GetScheduledCampaignsAsync()
        {
            return await _dbSet
                .Include(c => c.CampaignCategory)
                .Include(c => c.MailContent)
                .Include(c => c.ToConfig)
                .Where(c => c.IsScheduled && c.ScheduledTime <= DateTime.UtcNow)
                .ToListAsync();
        }

        public async Task<bool> IsNameExistsAsync(string campaignName, int? excludeCampaignId = null)
        {
            var query = _dbSet.Where(c => c.CampaignName.ToLower() == campaignName.ToLower());

            if (excludeCampaignId.HasValue)
            {
                query = query.Where(c => c.Id != excludeCampaignId.Value);
            }

            return await query.AnyAsync();
        }

        public override async Task<Campaign?> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(c => c.CampaignCategory)
                .Include(c => c.MailContent)
                .Include(c => c.ToConfig)
                .Include(c => c.CcConfig)
                .Include(c => c.BccConfig)
                .Include(c => c.CampaignAttachments)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Campaign?> GetByIdWithDetailsAsync(int id)
        {
            return await _dbSet
                .Include(c => c.CampaignCategory)
                .Include(c => c.MailContent)
                .Include(c => c.ToConfig)
                .Include(c => c.CcConfig)
                .Include(c => c.BccConfig)
                .Include(c => c.CampaignAttachments)
                    .ThenInclude(ca => ca.FileAttachment)
                .Include(c => c.CampaignExecutions)
                    .ThenInclude(e => e.CampaignExecutionDetails)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<(List<Campaign> Items, int TotalCount)> GetPagedWithSearchAsync(int page, int pageSize, string? searchTerm = null)
        {
            var query = _dbSet
                .Include(c => c.CampaignCategory)
                .Include(c => c.MailContent)
                .Include(c => c.ToConfig)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var lower = searchTerm.ToLower();
                query = query.Where(c => c.CampaignName.ToLower().Contains(lower) || c.CampaignCode.ToLower().Contains(lower));
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }
    }
}