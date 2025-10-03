using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public interface ICampaignSendRetryRepository : IGenericRepository<CampaignSendRetry>
    {
        Task<List<CampaignSendRetry>> GetByExecutionDetailIdAsync(int executionDetailId);
        Task<List<CampaignSendRetry>> GetByStatusAsync(string status);
        Task<CampaignSendRetry?> GetLatestAttemptAsync(int executionDetailId);
        Task<int> GetRetryCountAsync(int executionDetailId);
    }
}