using IrMailSystem.Shared.Entities.Templates;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories.Templates
{
    public interface ITemplateGroupRepository : IGenericRepository<TemplateGroup>
    {
        Task<TemplateGroup?> GetByCodeAsync(string groupCode);
        Task<bool> IsNameExistsAsync(string groupName, int? excludeGroupId = null);
        Task<List<TemplateGroup>> GetPagedWithTemplateCountAsync(int pageIndex, int pageSize);
    }
    public class TemplateGroupRepository : GenericRepository<TemplateGroup>, ITemplateGroupRepository
    {
        public TemplateGroupRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<TemplateGroup?> GetByCodeAsync(string groupCode)
        {
            return await _context.Set<TemplateGroup>()
                .Include(tg => tg.Templates)
                .FirstOrDefaultAsync(tg => tg.TemplateGroupCode == groupCode);
        }

        public async Task<bool> IsNameExistsAsync(string groupName, int? excludeGroupId = null)
        {
            var query = _context.Set<TemplateGroup>()
                .Where(tg => tg.TemplateGroupName == groupName && !tg.IsDeleted);

            if (excludeGroupId.HasValue)
            {
                query = query.Where(tg => tg.Id != excludeGroupId.Value);
            }

            return await query.AnyAsync();
        }

        public async Task<List<TemplateGroup>> GetPagedWithTemplateCountAsync(int pageIndex, int pageSize)
        {
            return await _context.Set<TemplateGroup>()
                .Include(tg => tg.Templates.Where(t => !t.IsDeleted))
                .Where(tg => !tg.IsDeleted)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
    }
}