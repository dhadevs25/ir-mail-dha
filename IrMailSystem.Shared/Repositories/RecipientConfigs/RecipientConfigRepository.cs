using IrMailSystem.Shared.Entities.RecipientConfigs;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories
{
    public interface IRecipientConfigRepository : IGenericRepository<RecipientConfig>
    {
        // Basic queries
        Task<RecipientConfig?> GetByCodeAsync(string configCode);
        Task<List<RecipientConfig>> GetByTypeAsync(string configType);
        Task<bool> IsCodeExistsAsync(string configCode, int? excludeId = null);

        // With navigation properties
        Task<RecipientConfig?> GetWithClientsAsync(int id);
        Task<RecipientConfig?> GetWithFullDetailsAsync(int id);

        // Base configurations
        Task<List<RecipientConfig>> GetBaseConfigsAsync();
        Task<RecipientConfig?> GetBaseConfigByTypeAsync(string configType);

        // Advanced queries for business logic
        Task<List<RecipientConfig>> GetActiveConfigsAsync();
        Task<List<RecipientConfig>> SearchConfigsAsync(string? searchTerm, string? configType = null);
        Task<(List<RecipientConfig> Items, int TotalCount)> GetPagedWithSearchAsync(
            int page, int pageSize, string? searchTerm = null, string? configType = null);

        // Statistics and reporting
        Task<Dictionary<string, int>> GetConfigTypeCountsAsync();
        Task<int> GetClientCountByConfigAsync(int recipientConfigId);
    }
    public class RecipientConfigRepository : GenericRepository<RecipientConfig>, IRecipientConfigRepository
    {
        public RecipientConfigRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<RecipientConfig?> GetByCodeAsync(string configCode)
        {
            return await _context.RecipientConfigs
                .FirstOrDefaultAsync(rc => rc.ConfigCode == configCode);
        }

        public async Task<List<RecipientConfig>> GetByTypeAsync(string configType)
        {
            return await _context.RecipientConfigs
                .Where(rc => rc.ConfigType == configType)
                .ToListAsync();
        }

        public async Task<bool> IsCodeExistsAsync(string configCode, int? excludeId = null)
        {
            var query = _context.RecipientConfigs.Where(rc => rc.ConfigCode == configCode);

            if (excludeId.HasValue)
            {
                query = query.Where(rc => rc.Id != excludeId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task<RecipientConfig?> GetWithClientsAsync(int id)
        {
            return await _context.RecipientConfigs
                .Include(rc => rc.ClientConfigs)
                .Include(rc => rc.ImportedClients)
                .FirstOrDefaultAsync(rc => rc.Id == id);
        }

        public async Task<RecipientConfig?> GetWithFullDetailsAsync(int id)
        {
            return await _context.RecipientConfigs
                .Include(rc => rc.ClientConfigs)
                .Include(rc => rc.ClientGroupConfigs)
                .Include(rc => rc.ImportedClients)
                .FirstOrDefaultAsync(rc => rc.Id == id);
        }

        public async Task<List<RecipientConfig>> GetBaseConfigsAsync()
        {
            return await _context.RecipientConfigs
                .Where(rc => rc.IsBase)
                .ToListAsync();
        }

        public async Task<RecipientConfig?> GetBaseConfigByTypeAsync(string configType)
        {
            return await _context.RecipientConfigs
                .FirstOrDefaultAsync(rc => rc.ConfigType == configType && rc.IsBase);
        }

        public async Task<List<RecipientConfig>> GetActiveConfigsAsync()
        {
            return await _context.RecipientConfigs
                .Where(rc => !rc.IsDeleted)
                .ToListAsync();
        }

        public async Task<List<RecipientConfig>> SearchConfigsAsync(string? searchTerm, string? configType = null)
        {
            var query = _context.RecipientConfigs.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(rc => rc.ConfigName!.Contains(searchTerm) ||
                                         rc.ConfigCode.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(configType))
            {
                query = query.Where(rc => rc.ConfigType == configType);
            }

            return await query.ToListAsync();
        }

        public async Task<(List<RecipientConfig> Items, int TotalCount)> GetPagedWithSearchAsync(
            int page, int pageSize, string? searchTerm = null, string? configType = null)
        {
            var query = _context.RecipientConfigs.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(rc => rc.ConfigName!.Contains(searchTerm) ||
                                         rc.ConfigCode.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(configType))
            {
                query = query.Where(rc => rc.ConfigType == configType);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<Dictionary<string, int>> GetConfigTypeCountsAsync()
        {
            return await _context.RecipientConfigs
                .GroupBy(rc => rc.ConfigType)
                .ToDictionaryAsync(g => g.Key, g => g.Count());
        }

        public async Task<int> GetClientCountByConfigAsync(int recipientConfigId)
        {
            var clientConfigCount = await _context.ClientConfigs
                .CountAsync(cc => cc.RecipientConfigId == recipientConfigId);

            var importedClientCount = await _context.ImportedClients
                .CountAsync(ic => ic.RecipientConfigId == recipientConfigId);

            var groupConfigCount = await _context.ClientGroupConfigs
                .CountAsync(cgc => cgc.RecipientConfigId == recipientConfigId);

            return clientConfigCount + importedClientCount + groupConfigCount;
        }
    }
}