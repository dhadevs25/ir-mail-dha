using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public class CampaignAttachmentRepository : GenericRepository<CampaignAttachment>, ICampaignAttachmentRepository
    {
        public CampaignAttachmentRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<CampaignAttachment>> GetByCampaignIdAsync(int campaignId)
        {
            return await _dbSet
                .Include(ca => ca.FileAttachment)
                .Where(ca => ca.CampaignId == campaignId)
                .ToListAsync();
        }

        public async Task<CampaignAttachment?> GetByCampaignAndFileIdAsync(int campaignId, int fileId)
        {
            return await _dbSet
                .Include(ca => ca.FileAttachment)
                .Include(ca => ca.Campaign)
                .FirstOrDefaultAsync(ca => ca.CampaignId == campaignId && ca.FileId == fileId);
        }

        public async Task<bool> ExistsAsync(int campaignId, int fileId)
        {
            return await _dbSet.AnyAsync(ca => ca.CampaignId == campaignId && ca.FileId == fileId);
        }
    }
}