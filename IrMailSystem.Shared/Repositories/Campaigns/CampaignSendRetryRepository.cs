using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Repositories
{
    public class CampaignSendRetryRepository : GenericRepository<CampaignSendRetry>, ICampaignSendRetryRepository
    {
        public CampaignSendRetryRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<CampaignSendRetry>> GetByExecutionDetailIdAsync(int executionDetailId)
        {
            return await _dbSet
                .Include(csr => csr.ExecutionDetail)
                .Include(csr => csr.SmtpConfig)
                .Where(csr => csr.ExecutionDetailId == executionDetailId)
                .OrderBy(csr => csr.AttemptNumber)
                .ToListAsync();
        }

        public async Task<List<CampaignSendRetry>> GetByStatusAsync(string status)
        {
            return await _dbSet
                .Include(csr => csr.ExecutionDetail)
                .Include(csr => csr.SmtpConfig)
                .Where(csr => csr.Status == status)
                .ToListAsync();
        }

        public async Task<CampaignSendRetry?> GetLatestAttemptAsync(int executionDetailId)
        {
            return await _dbSet
                .Include(csr => csr.ExecutionDetail)
                .Include(csr => csr.SmtpConfig)
                .Where(csr => csr.ExecutionDetailId == executionDetailId)
                .OrderByDescending(csr => csr.AttemptNumber)
                .FirstOrDefaultAsync();
        }

        public async Task<int> GetRetryCountAsync(int executionDetailId)
        {
            return await _dbSet.CountAsync(csr => csr.ExecutionDetailId == executionDetailId);
        }
    }
}