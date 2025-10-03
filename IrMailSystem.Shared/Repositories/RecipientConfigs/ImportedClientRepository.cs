using IrMailSystem.Shared.Entities.RecipientConfigs;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace IrMailSystem.Shared.Repositories
{
    public interface IImportedClientRepository : IGenericRepository<ImportedClient>
    {
        // Basic queries by config
        Task<List<ImportedClient>> GetByRecipientConfigIdAsync(int recipientConfigId);
        Task<bool> IsEmailExistsInConfigAsync(string email, int recipientConfigId, int? excludeId = null);
        Task<bool> IsEmailExistsAsync(string email, int recipientConfigId, int? excludeId = null);
        Task<bool> DeleteByRecipientConfigIdAsync(int recipientConfigId);
        Task<List<string>> GetEmailsByConfigIdAsync(int recipientConfigId);

        // Import/Export specific operations
        Task<List<ImportedClient>> BulkImportClientsAsync(List<ImportedClient> clients);
        Task<bool> BulkDeleteByEmailsAsync(List<string> emails, int recipientConfigId);
        Task<List<ImportedClient>> GetByEmailListAsync(List<string> emails, int recipientConfigId);

        // Search and filtering
        Task<List<ImportedClient>> SearchClientsAsync(int recipientConfigId, string? searchTerm);
        Task<List<ImportedClient>> GetClientsByFilterAsync(int recipientConfigId,
            Expression<Func<ImportedClient, bool>>? filter = null);

        // Pagination with search
        Task<(List<ImportedClient> Items, int TotalCount)> GetPagedWithSearchAsync(
            int recipientConfigId, int page, int pageSize, string? searchTerm = null);

        // Validation and duplicates
        Task<List<ImportedClient>> FindDuplicateEmailsAsync(int recipientConfigId);
        Task<List<ImportedClient>> FindDuplicatesByEmailAsync(int recipientConfigId);
        Task<List<ImportedClient>> ValidateAndGetInvalidClientsAsync(int recipientConfigId);

        // Statistics
        Task<int> GetTotalClientCountAsync(int recipientConfigId);
        Task<Dictionary<string, int>> GetClientStatsByConfigAsync(int recipientConfigId);
    }
    public class ImportedClientRepository : GenericRepository<ImportedClient>, IImportedClientRepository
    {
        public ImportedClientRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<List<ImportedClient>> GetByRecipientConfigIdAsync(int recipientConfigId)
        {
            return await _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId)
                .ToListAsync();
        }

        public async Task<bool> IsEmailExistsInConfigAsync(string email, int recipientConfigId, int? excludeId = null)
        {
            var query = _context.ImportedClients
                .Where(ic => ic.Email == email && ic.RecipientConfigId == recipientConfigId);

            if (excludeId.HasValue)
            {
                query = query.Where(ic => ic.Id != excludeId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task<bool> IsEmailExistsAsync(string email, int recipientConfigId, int? excludeId = null)
        {
            return await IsEmailExistsInConfigAsync(email, recipientConfigId, excludeId);
        }

        public async Task<List<string>> GetEmailsByConfigIdAsync(int recipientConfigId)
        {
            return await _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId)
                .Select(ic => ic.Email)
                .ToListAsync();
        }

        public async Task<bool> DeleteByRecipientConfigIdAsync(int recipientConfigId)
        {
            var clients = await _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId)
                .ToListAsync();

            if (clients.Any())
            {
                _context.ImportedClients.RemoveRange(clients);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<List<ImportedClient>> BulkImportClientsAsync(List<ImportedClient> clients)
        {
            try
            {
                await _context.ImportedClients.AddRangeAsync(clients);
                await _context.SaveChangesAsync();
                return clients;
            }
            catch
            {
                return new List<ImportedClient>();
            }
        }

        public async Task<bool> BulkDeleteByEmailsAsync(List<string> emails, int recipientConfigId)
        {
            var clients = await _context.ImportedClients
                .Where(ic => emails.Contains(ic.Email) && ic.RecipientConfigId == recipientConfigId)
                .ToListAsync();

            if (clients.Any())
            {
                _context.ImportedClients.RemoveRange(clients);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<List<ImportedClient>> GetByEmailListAsync(List<string> emails, int recipientConfigId)
        {
            return await _context.ImportedClients
                .Where(ic => emails.Contains(ic.Email) && ic.RecipientConfigId == recipientConfigId)
                .ToListAsync();
        }

        public async Task<List<ImportedClient>> SearchClientsAsync(int recipientConfigId, string? searchTerm)
        {
            var query = _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId);

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(ic =>
                    ic.Email.Contains(searchTerm) ||
                    (ic.FullName != null && ic.FullName.Contains(searchTerm)) ||
                    (ic.UserName != null && ic.UserName.Contains(searchTerm)) ||
                    (ic.Phone != null && ic.Phone.Contains(searchTerm))
                );
            }

            return await query.ToListAsync();
        }

        public async Task<List<ImportedClient>> GetClientsByFilterAsync(int recipientConfigId,
            Expression<Func<ImportedClient, bool>>? filter = null)
        {
            var query = _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId);

            if (filter != null)
            {
                query = query.Where(filter);
            }

            return await query.ToListAsync();
        }

        public async Task<(List<ImportedClient> Items, int TotalCount)> GetPagedWithSearchAsync(
            int recipientConfigId, int page, int pageSize, string? searchTerm = null)
        {
            var query = _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId);

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(ic =>
                    ic.Email.Contains(searchTerm) ||
                    (ic.FullName != null && ic.FullName.Contains(searchTerm)) ||
                    (ic.UserName != null && ic.UserName.Contains(searchTerm))
                );
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<List<ImportedClient>> FindDuplicateEmailsAsync(int recipientConfigId)
        {
            var duplicateEmails = await _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId)
                .GroupBy(ic => ic.Email)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToListAsync();

            return await _context.ImportedClients
                .Where(ic => duplicateEmails.Contains(ic.Email) && ic.RecipientConfigId == recipientConfigId)
                .ToListAsync();
        }

        public async Task<List<ImportedClient>> FindDuplicatesByEmailAsync(int recipientConfigId)
        {
            return await FindDuplicateEmailsAsync(recipientConfigId);
        }

        public async Task<List<ImportedClient>> ValidateAndGetInvalidClientsAsync(int recipientConfigId)
        {
            return await _context.ImportedClients
                .Where(ic => ic.RecipientConfigId == recipientConfigId &&
                           (string.IsNullOrEmpty(ic.Email) ||
                            !ic.Email.Contains("@"))) // Basic email validation
                .ToListAsync();
        }

        public async Task<int> GetTotalClientCountAsync(int recipientConfigId)
        {
            return await _context.ImportedClients
                .CountAsync(ic => ic.RecipientConfigId == recipientConfigId);
        }

        public async Task<Dictionary<string, int>> GetClientStatsByConfigAsync(int recipientConfigId)
        {
            var stats = new Dictionary<string, int>();

            stats["Total"] = await GetTotalClientCountAsync(recipientConfigId);
            stats["WithPhone"] = await _context.ImportedClients
                .CountAsync(ic => ic.RecipientConfigId == recipientConfigId &&
                                 !string.IsNullOrEmpty(ic.Phone));
            stats["WithFullName"] = await _context.ImportedClients
                .CountAsync(ic => ic.RecipientConfigId == recipientConfigId &&
                                 !string.IsNullOrEmpty(ic.FullName));
            stats["WithAddress"] = await _context.ImportedClients
                .CountAsync(ic => ic.RecipientConfigId == recipientConfigId &&
                                 !string.IsNullOrEmpty(ic.Address));

            return stats;
        }
    }
}