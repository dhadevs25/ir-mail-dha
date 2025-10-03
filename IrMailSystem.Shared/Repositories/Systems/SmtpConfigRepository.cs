
using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Systems;

namespace IrMailSystem.Shared.Repositories;

public interface ISmtpConfigRepository : IGenericRepository<SmtpConfig>
{
    Task<List<SmtpConfig>> GetActiveConfigsAsync();
    Task<SmtpConfig?> GetByOrderAsync(int order);
    Task<bool> IsSenderEmailExistsAsync(string senderEmail, int? excludeConfigId = null);
}
public class SmtpConfigRepository : GenericRepository<SmtpConfig>, ISmtpConfigRepository
{
    public SmtpConfigRepository(IrMailSystemDbContext context) : base(context)
    {
    }

    public async Task<List<SmtpConfig>> GetActiveConfigsAsync()
    {
        return await _context.SmtpConfigs
            .Where(sc => sc.IsActive)
            .OrderBy(sc => sc.Order)
            .ToListAsync();
    }

    public async Task<SmtpConfig?> GetByOrderAsync(int order)
    {
        return await _context.SmtpConfigs
            .FirstOrDefaultAsync(sc => sc.Order == order);
    }

    public async Task<bool> IsSenderEmailExistsAsync(string senderEmail, int? excludeConfigId = null)
    {
        var query = _context.SmtpConfigs.Where(sc => sc.SenderEmail == senderEmail);

        if (excludeConfigId.HasValue)
        {
            query = query.Where(sc => sc.Id != excludeConfigId.Value);
        }

        return await query.AnyAsync();
    }
}