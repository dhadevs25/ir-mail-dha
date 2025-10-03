using IrMailSystem.Shared.Entities.MailContents;

namespace IrMailSystem.Shared.Repositories
{
    public interface IMailContentRepository : IGenericRepository<MailContent>
    {
        Task<MailContent?> GetWithImagesAsync(int id);
        Task<List<MailContent>> GetByTemplateIdAsync(int templateId);
        Task<List<MailContent>> GetByLayoutIdAsync(int layoutId);
        Task<MailContent?> GetByCampaignIdAsync(int campaignId);
    }

    public interface IMailContentImageRepository : IGenericRepository<MailContentImage>
    {
        Task<List<MailContentImage>> GetByMailContentIdAsync(int mailContentId);
        Task<bool> DeleteByMailContentIdAsync(int mailContentId);
    }
}