using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Repositories
{
    public class CampaignExecutionRepository : GenericRepository<CampaignExecution>, ICampaignExecutionRepository
    {
        public CampaignExecutionRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<CampaignExecution>> GetByCampaignIdAsync(int campaignId)
        {
            return await _dbSet
                .Where(e => e.CampaignId == campaignId)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();
        }

        public async Task<CampaignExecution?> GetLatestExecutionAsync(int campaignId)
        {
            return await _dbSet
                .Where(e => e.CampaignId == campaignId)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync();
        }

        // Production helpers
        public async Task<int> CreateExecutionAsync(int campaignId, string mode, string? executedBy)
        {
            var execMode = ExecutionMode.Immediate;
            if (!string.IsNullOrEmpty(mode) && Enum.TryParse<ExecutionMode>(mode, true, out var parsedMode))
            {
                execMode = parsedMode;
            }

            var execution = new CampaignExecution
            {
                CampaignId = campaignId,
                ExecutionMode = execMode,
                Status = ExecutionStatus.Queued,
                ExecutedBy = executedBy,
                CreatedAt = DateTime.UtcNow
            };

            await _dbSet.AddAsync(execution);
            await _context.SaveChangesAsync();
            return execution.Id;
        }

        public async Task<bool> UpdateStatusAsync(int executionId, string fromStatus, string toStatus)
        {
            var exec = await GetByIdAsync(executionId);
            if (exec == null) return false;

            if (!Enum.TryParse<ExecutionStatus>(fromStatus, true, out var fromEnum))
            {
                // try tolerant comparison
                if (!string.Equals(exec.Status.ToString(), fromStatus, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            else
            {
                if (exec.Status != fromEnum) return false;
            }

            if (Enum.TryParse<ExecutionStatus>(toStatus, true, out var toEnum))
            {
                exec.Status = toEnum;
            }
            else
            {
                return false; // invalid target status
            }

            exec.UpdatedAt = DateTime.UtcNow;
            await UpdateAsync(exec);
            return true;
        }
        // Note: Scheduled pickup should query Campaigns (IsScheduled + ScheduledTime) rather than executions.
    }
}