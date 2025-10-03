using IrMailSystem.Shared.Entities.Templates;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories.Templates
{
    public interface ILayoutRepository : IGenericRepository<Layout>
    {
        Task<Layout?> GetByCodeAsync(string layoutCode);
        Task<bool> IsNameExistsAsync(string layoutName, int? excludeLayoutId = null);
        Task<List<Layout>> GetActiveLayoutsAsync();
    }
    public class LayoutRepository : GenericRepository<Layout>, ILayoutRepository
    {
        public LayoutRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<Layout?> GetByCodeAsync(string layoutCode)
        {
            return await _context.Set<Layout>()
                .Include(l => l.MailContent)
                .FirstOrDefaultAsync(l => l.LayoutCode == layoutCode);
        }

        public async Task<bool> IsNameExistsAsync(string layoutName, int? excludeLayoutId = null)
        {
            var query = _context.Set<Layout>()
                .Where(l => l.LayoutName == layoutName);

            if (excludeLayoutId.HasValue)
            {
                query = query.Where(l => l.Id != excludeLayoutId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task<List<Layout>> GetActiveLayoutsAsync()
        {
            return await _context.Set<Layout>()
                .Include(l => l.MailContent)
                .Where(l => l.MailContent != null) // Only layouts with content
                .OrderBy(l => l.LayoutName)
                .ToListAsync();
        }
    }
}