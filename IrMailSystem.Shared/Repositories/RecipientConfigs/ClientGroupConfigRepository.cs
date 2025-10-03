using IrMailSystem.Shared.Entities.RecipientConfigs;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories
{
    public interface IClientGroupConfigRepository : IGenericRepository<ClientGroupConfig>
    {
        // Basic queries
        Task<List<ClientGroupConfig>> GetByRecipientConfigIdAsync(int recipientConfigId);
        Task<bool> DeleteByRecipientConfigIdAsync(int recipientConfigId);

        // Group-specific operations
        Task<List<ClientGroupConfig>> GetByGroupIdAsync(int groupId);
        Task<List<ClientGroupConfig>> GetByGroupIdsAsync(List<int> groupIds);
        Task<bool> IsGroupExistsInConfigAsync(int groupId, int recipientConfigId, int? excludeId = null);

        // Bulk operations
        Task<bool> BulkAddGroupConfigsAsync(List<ClientGroupConfig> groupConfigs);
        Task<bool> BulkDeleteByGroupIdsAsync(List<int> groupIds, int recipientConfigId);

        // Business logic helpers
        Task<List<int>> GetGroupIdsByConfigAsync(int recipientConfigId);
        Task<Dictionary<int, List<int>>> GetGroupsByConfigsAsync(List<int> recipientConfigIds);

        // Validation
        Task<bool> ValidateGroupConfigAsync(int groupId, int recipientConfigId);
    }
    public class ClientGroupConfigRepository : GenericRepository<ClientGroupConfig>, IClientGroupConfigRepository
    {
        public ClientGroupConfigRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<ClientGroupConfig>> GetByRecipientConfigIdAsync(int recipientConfigId)
        {
            return await _context.ClientGroupConfigs
                .Where(cgc => cgc.RecipientConfigId == recipientConfigId)
                .ToListAsync();
        }

        public async Task<bool> DeleteByRecipientConfigIdAsync(int recipientConfigId)
        {
            var configs = await _context.ClientGroupConfigs
                .Where(cgc => cgc.RecipientConfigId == recipientConfigId)
                .ToListAsync();

            if (configs.Any())
            {
                _context.ClientGroupConfigs.RemoveRange(configs);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<List<ClientGroupConfig>> GetByGroupIdAsync(int groupId)
        {
            return await _context.ClientGroupConfigs
                .Where(cgc => cgc.GroupId == groupId)
                .ToListAsync();
        }

        public async Task<List<ClientGroupConfig>> GetByGroupIdsAsync(List<int> groupIds)
        {
            return await _context.ClientGroupConfigs
                .Where(cgc => groupIds.Contains(cgc.GroupId))
                .ToListAsync();
        }

        public async Task<bool> IsGroupExistsInConfigAsync(int groupId, int recipientConfigId, int? excludeId = null)
        {
            var query = _context.ClientGroupConfigs
                .Where(cgc => cgc.GroupId == groupId && cgc.RecipientConfigId == recipientConfigId);

            if (excludeId.HasValue)
            {
                query = query.Where(cgc => cgc.Id != excludeId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task<bool> BulkAddGroupConfigsAsync(List<ClientGroupConfig> groupConfigs)
        {
            try
            {
                await _context.ClientGroupConfigs.AddRangeAsync(groupConfigs);
                return await _context.SaveChangesAsync() > 0;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> BulkDeleteByGroupIdsAsync(List<int> groupIds, int recipientConfigId)
        {
            var configs = await _context.ClientGroupConfigs
                .Where(cgc => groupIds.Contains(cgc.GroupId) && cgc.RecipientConfigId == recipientConfigId)
                .ToListAsync();

            if (configs.Any())
            {
                _context.ClientGroupConfigs.RemoveRange(configs);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<List<int>> GetGroupIdsByConfigAsync(int recipientConfigId)
        {
            return await _context.ClientGroupConfigs
                .Where(cgc => cgc.RecipientConfigId == recipientConfigId)
                .Select(cgc => cgc.GroupId)
                .ToListAsync();
        }

        public async Task<Dictionary<int, List<int>>> GetGroupsByConfigsAsync(List<int> recipientConfigIds)
        {
            var configs = await _context.ClientGroupConfigs
                .Where(cgc => recipientConfigIds.Contains(cgc.RecipientConfigId))
                .ToListAsync();

            return configs
                .GroupBy(cgc => cgc.RecipientConfigId)
                .ToDictionary(g => g.Key, g => g.Select(cgc => cgc.GroupId).ToList());
        }

        public async Task<bool> ValidateGroupConfigAsync(int groupId, int recipientConfigId)
        {
            // Basic validation - check if the combination exists
            var exists = await IsGroupExistsInConfigAsync(groupId, recipientConfigId);

            // Additional business validation can be added here
            // For example: check if recipientConfig exists, if group is valid, etc.
            var configExists = await _context.RecipientConfigs
                .AnyAsync(rc => rc.Id == recipientConfigId && !rc.IsDeleted);

            return !exists && configExists;
        }
    }
}