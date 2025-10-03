using IrMailSystem.Shared.Entities.Templates;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories.Templates
{
    public interface ITemplateRepository : IGenericRepository<Template>
    {
        Task<Template?> GetByCodeAsync(string templateCode);
        Task<List<Template>> GetByGroupIdAsync(int groupId);
        Task<bool> IsNameExistsAsync(string templateName, int? excludeTemplateId = null);
    }
    public class TemplateRepository : GenericRepository<Template>, ITemplateRepository
    {
        public TemplateRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<Template?> GetByCodeAsync(string templateCode)
        {
            return await _context.Set<Template>()
                .Include(t => t.TemplateGroup)
                .Include(t => t.MailContent)
                .FirstOrDefaultAsync(t => t.TemplateCode == templateCode);
        }

        public async Task<List<Template>> GetByGroupIdAsync(int groupId)
        {
            return await _context.Set<Template>()
                .Include(t => t.TemplateGroup)
                .Include(t => t.MailContent)
                .Where(t => t.TemplateGroupId == groupId)
                .OrderBy(t => t.TemplateName)
                .ToListAsync();
        }

        public async Task<bool> IsNameExistsAsync(string templateName, int? excludeTemplateId = null)
        {
            var query = _context.Set<Template>()
                .Where(t => t.TemplateName == templateName);

            if (excludeTemplateId.HasValue)
            {
                query = query.Where(t => t.Id != excludeTemplateId.Value);
            }

            return await query.AnyAsync();
        }
    }
}