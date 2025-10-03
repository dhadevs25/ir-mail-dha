using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public interface ICampaignAttachmentRepository : IGenericRepository<CampaignAttachment>
    {
        Task<List<CampaignAttachment>> GetByCampaignIdAsync(int campaignId);
        Task<CampaignAttachment?> GetByCampaignAndFileIdAsync(int campaignId, int fileId);
        Task<bool> ExistsAsync(int campaignId, int fileId);
    }
}