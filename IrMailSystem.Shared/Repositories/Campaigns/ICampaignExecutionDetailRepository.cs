using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Repositories
{
    public interface ICampaignExecutionDetailRepository : IGenericRepository<CampaignExecutionDetail>
    {
        Task<List<CampaignExecutionDetail>> GetByExecutionIdAsync(int executionId);
        Task<List<CampaignExecutionDetail>> GetByStatusAsync(EmailStatus status);
        Task<CampaignExecutionDetail?> GetByExecutionAndEmailAsync(int executionId, string email);
        Task<int> GetCountByExecutionIdAsync(int executionId);
        Task<int> GetCountByExecutionIdAndStatusAsync(int executionId, EmailStatus status);
    }
}