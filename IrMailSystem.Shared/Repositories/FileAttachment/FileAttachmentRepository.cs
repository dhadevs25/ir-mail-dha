using IrMailSystem.Shared.Entities.Systems;
using Microsoft.EntityFrameworkCore;
namespace IrMailSystem.Shared.Repositories
{
    public interface IFileAttachmentRepository : IGenericRepository<FileAttachment>
    {
        Task<FileAttachment?> GetByFileNameAsync(string fileName);
        Task<List<FileAttachment>> GetByMimeTypeAsync(string mimeType);
        Task<bool> IsFileNameExistsAsync(string fileName, int? excludeId = null);
    }
    public class FileAttachmentRepository : GenericRepository<FileAttachment>, IFileAttachmentRepository
    {
        public FileAttachmentRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<FileAttachment?> GetByFileNameAsync(string fileName)
        {
            return await _context.FileAttachments
                .FirstOrDefaultAsync(fa => fa.FileName == fileName);
        }

        public async Task<List<FileAttachment>> GetByMimeTypeAsync(string mimeType)
        {
            return await _context.FileAttachments
                .Where(fa => fa.MineType == mimeType)
                .ToListAsync();
        }

        public async Task<bool> IsFileNameExistsAsync(string fileName, int? excludeId = null)
        {
            var query = _context.FileAttachments.Where(fa => fa.FileName == fileName);

            if (excludeId.HasValue)
            {
                query = query.Where(fa => fa.Id != excludeId.Value);
            }

            return await query.AnyAsync();
        }
    }
}