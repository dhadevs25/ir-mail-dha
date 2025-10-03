using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public interface ICampaignExecutionRepository : IGenericRepository<CampaignExecution>
    {
        Task<List<CampaignExecution>> GetByCampaignIdAsync(int campaignId);
        Task<CampaignExecution?> GetLatestExecutionAsync(int campaignId);
    }
}