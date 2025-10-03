using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Repositories
{
    public class CampaignExecutionDetailRepository : GenericRepository<CampaignExecutionDetail>, ICampaignExecutionDetailRepository
    {
        public CampaignExecutionDetailRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<CampaignExecutionDetail>> GetByExecutionIdAsync(int executionId)
        {
            return await _dbSet
                .Include(ced => ced.CampaignExecution)
                .Where(ced => ced.CampaignExecutionId == executionId)
                .ToListAsync();
        }

        public async Task<List<CampaignExecutionDetail>> GetByStatusAsync(EmailStatus status)
        {
            return await _dbSet
                .Include(ced => ced.CampaignExecution)
        .Where(ced => ced.Status == status)
                .ToListAsync();
        }

        public async Task<CampaignExecutionDetail?> GetByExecutionAndEmailAsync(int executionId, string email)
        {
            return await _dbSet
                .Include(ced => ced.CampaignExecution)
                .Include(ced => ced.CampaignSendRetries)
                .FirstOrDefaultAsync(ced => ced.CampaignExecutionId == executionId && ced.Email == email);
        }

        public async Task<int> GetCountByExecutionIdAsync(int executionId)
        {
            return await _dbSet.CountAsync(ced => ced.CampaignExecutionId == executionId);
        }

        public async Task<int> GetCountByExecutionIdAndStatusAsync(int executionId, EmailStatus status)
        {
            return await _dbSet.CountAsync(ced => ced.CampaignExecutionId == executionId && ced.Status == status);
        }

        // Production helpers
        public async Task<List<CampaignExecutionDetail>> DequeuePendingBatchAsync(int executionId, int take)
        {
            // naive implementation: select pending, order by id, update status to SENDING in-memory then save
            var items = await _dbSet
                .Where(d => d.CampaignExecutionId == executionId && d.Status == EmailStatus.Pending)
                .OrderBy(d => d.Id)
                .Take(take)
                .ToListAsync();

            if (!items.Any()) return items;

            foreach (var it in items)
            {
                it.Status = EmailStatus.Sending;
                it.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return items;
        }

        public async Task BulkInsertAsync(IEnumerable<CampaignExecutionDetail> details)
        {
            await _dbSet.AddRangeAsync(details);
        }

        public async Task MarkSuccessAsync(int detailId)
        {
            var item = await GetByIdAsync(detailId);
            if (item == null) return;
            item.Status = EmailStatus.Success;
            item.UpdatedAt = DateTime.UtcNow;
            await UpdateAsync(item);
        }

        public async Task MarkFailedAsync(int detailId, string? reason = null)
        {
            var item = await GetByIdAsync(detailId);
            if (item == null) return;
            item.Status = EmailStatus.Failed;
            item.UpdatedAt = DateTime.UtcNow;
            await UpdateAsync(item);
        }

        public async Task<List<int>> GetFailedIdsAsync(int executionId, int take)
        {
            return await _dbSet
                .Where(d => d.CampaignExecutionId == executionId && d.Status == EmailStatus.Failed)
                .OrderBy(d => d.Id)
                .Take(take)
                .Select(d => d.Id)
                .ToListAsync();
        }

        public async Task<Dictionary<string, int>> GetStatsAsync(int executionId)
        {
            var pending = await GetCountByExecutionIdAndStatusAsync(executionId, EmailStatus.Pending);
            var sending = await GetCountByExecutionIdAndStatusAsync(executionId, EmailStatus.Sending);
            var success = await GetCountByExecutionIdAndStatusAsync(executionId, EmailStatus.Success);
            var failed = await GetCountByExecutionIdAndStatusAsync(executionId, EmailStatus.Failed);

            return new Dictionary<string, int>
            {
                { "Pending", pending },
                { "Sending", sending },
                { "Success", success },
                { "Failed", failed }
            };
        }
    }
}