using IrMailSystem.Shared.Entities.RecipientConfigs;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories
{
    public interface IClientConfigRepository : IGenericRepository<ClientConfig>
    {
        // Basic queries
        Task<List<ClientConfig>> GetByRecipientConfigIdAsync(int recipientConfigId);
        Task<bool> IsClientIdExistsInConfigAsync(string clientId, int recipientConfigId, int? excludeId = null);
        Task<bool> IsClientExistsAsync(string clientId, int recipientConfigId, int? excludeId = null);
        Task<bool> DeleteByRecipientConfigIdAsync(int recipientConfigId);

        // Client-specific operations
        Task<ClientConfig?> GetByClientIdAndConfigAsync(string clientId, int recipientConfigId);
        Task<List<ClientConfig>> GetByClientIdsAsync(List<string> clientIds, int recipientConfigId);
        Task<bool> BulkAddClientConfigsAsync(List<ClientConfig> clientConfigs);
        Task<bool> BulkDeleteByClientIdsAsync(List<string> clientIds, int recipientConfigId);

        // Validation and business logic
        Task<List<string>> GetExistingClientIdsAsync(List<string> clientIds, int recipientConfigId);
        Task<List<ClientConfig>> GetConfigsForClientsAsync(List<string> clientIds);

        // Reporting
        Task<Dictionary<int, int>> GetClientCountsByConfigAsync();
    }
    public class ClientConfigRepository : GenericRepository<ClientConfig>, IClientConfigRepository
    {
        public ClientConfigRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<ClientConfig>> GetByRecipientConfigIdAsync(int recipientConfigId)
        {
            return await _context.ClientConfigs
                .Where(cc => cc.RecipientConfigId == recipientConfigId)
                .ToListAsync();
        }

        public async Task<bool> IsClientIdExistsInConfigAsync(string clientId, int recipientConfigId, int? excludeId = null)
        {
            // Check if ClientId exists in the specific RecipientConfig
            var query = _context.ClientConfigs
                .Where(cc => cc.ClientId == clientId && cc.RecipientConfigId == recipientConfigId);

            if (excludeId.HasValue)
            {
                query = query.Where(cc => cc.Id != excludeId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task<bool> IsClientExistsAsync(string clientId, int recipientConfigId, int? excludeId = null)
        {
            return await IsClientIdExistsInConfigAsync(clientId, recipientConfigId, excludeId);
        }

        public async Task<bool> DeleteByRecipientConfigIdAsync(int recipientConfigId)
        {
            var configs = await _context.ClientConfigs
                .Where(cc => cc.RecipientConfigId == recipientConfigId)
                .ToListAsync();

            if (configs.Any())
            {
                _context.ClientConfigs.RemoveRange(configs);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<ClientConfig?> GetByClientIdAndConfigAsync(string clientId, int recipientConfigId)
        {
            return await _context.ClientConfigs
                .FirstOrDefaultAsync(cc => cc.ClientId == clientId && cc.RecipientConfigId == recipientConfigId);
        }

        public async Task<List<ClientConfig>> GetByClientIdsAsync(List<string> clientIds, int recipientConfigId)
        {
            return await _context.ClientConfigs
                .Where(cc => clientIds.Contains(cc.ClientId) && cc.RecipientConfigId == recipientConfigId)
                .ToListAsync();
        }

        public async Task<bool> BulkAddClientConfigsAsync(List<ClientConfig> clientConfigs)
        {
            try
            {
                await _context.ClientConfigs.AddRangeAsync(clientConfigs);
                return await _context.SaveChangesAsync() > 0;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> BulkDeleteByClientIdsAsync(List<string> clientIds, int recipientConfigId)
        {
            var configs = await _context.ClientConfigs
                .Where(cc => clientIds.Contains(cc.ClientId) && cc.RecipientConfigId == recipientConfigId)
                .ToListAsync();

            if (configs.Any())
            {
                _context.ClientConfigs.RemoveRange(configs);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<List<string>> GetExistingClientIdsAsync(List<string> clientIds, int recipientConfigId)
        {
            return await _context.ClientConfigs
                .Where(cc => clientIds.Contains(cc.ClientId) && cc.RecipientConfigId == recipientConfigId)
                .Select(cc => cc.ClientId)
                .ToListAsync();
        }

        public async Task<List<ClientConfig>> GetConfigsForClientsAsync(List<string> clientIds)
        {
            return await _context.ClientConfigs
                .Where(cc => clientIds.Contains(cc.ClientId))
                .Include(cc => cc.RecipientConfig)
                .ToListAsync();
        }

        public async Task<Dictionary<int, int>> GetClientCountsByConfigAsync()
        {
            return await _context.ClientConfigs
                .GroupBy(cc => cc.RecipientConfigId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());
        }
    }
}