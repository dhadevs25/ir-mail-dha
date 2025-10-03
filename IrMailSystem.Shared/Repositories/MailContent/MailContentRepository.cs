using IrMailSystem.Shared.Entities.MailContents;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories
{
    public class MailContentRepository : GenericRepository<MailContent>, IMailContentRepository
    {
        public MailContentRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<MailContent?> GetWithImagesAsync(int id)
        {
            return await _context.MailContents
                .Include(mc => mc.MailContentImages)
                .FirstOrDefaultAsync(mc => mc.Id == id);
        }

        public async Task<List<MailContent>> GetByTemplateIdAsync(int templateId)
        {
            return await _context.MailContents
                .Include(mc => mc.MailContentImages)
                .Where(mc => mc.Template != null && mc.Template.Id == templateId)
                .ToListAsync();
        }

        public async Task<List<MailContent>> GetByLayoutIdAsync(int layoutId)
        {
            return await _context.MailContents
                .Include(mc => mc.MailContentImages)
                .Where(mc => mc.Layout != null && mc.Layout.Id == layoutId)
                .ToListAsync();
        }

        public async Task<MailContent?> GetByCampaignIdAsync(int campaignId)
        {
            var campaign = await _context.Campaigns
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == campaignId);

            if (campaign == null || !campaign.ContentId.HasValue)
                return null;

            var contentId = campaign.ContentId.Value;
            return await _context.MailContents
                .Include(mc => mc.MailContentImages)
                .FirstOrDefaultAsync(mc => mc.Id == contentId);
        }
    }

    public class MailContentImageRepository : GenericRepository<MailContentImage>, IMailContentImageRepository
    {
        public MailContentImageRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<MailContentImage>> GetByMailContentIdAsync(int mailContentId)
        {
            return await _context.MailContentImages
                .Where(mci => mci.ContentId == mailContentId)
                .ToListAsync();
        }

        public async Task<bool> DeleteByMailContentIdAsync(int mailContentId)
        {
            var images = await _context.MailContentImages
                .Where(mci => mci.ContentId == mailContentId)
                .ToListAsync();

            if (images.Any())
            {
                _context.MailContentImages.RemoveRange(images);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }
    }
}