using IrMailSystem.Shared.Entities.IrenderData;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories
{
    public class IrenderUserRepository : IIrenderUserRepository
    {
        private readonly IrenderDataContext _context;

        public IrenderUserRepository(IrenderDataContext context)
        {
            _context = context;
        }

        public async Task<IrenderUser?> GetByIdAsync(string id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<IrenderUser?> GetByEmailAsync(string email)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<IrenderUser?> GetByUserNameAsync(string userName)
        {
            return await _context.Users
                .FirstOrDefaultAsync(u => u.UserName == userName);
        }

        public async Task<List<IrenderUser>> GetByClassifyIdAsync(int classifyId)
        {
            return await _context.Users
                .Where(u => u.UserClassifyRels.Any(ucr => ucr.ClassifyId == classifyId))
                .ToListAsync();
        }

        public async Task<List<IrenderUser>> GetVerifiedUsersAsync()
        {
            return await _context.Users
                .Where(u => u.EmailVerified == true)
                .ToListAsync();
        }

        public async Task<List<IrenderUser>> GetByRegionAsync(string region)
        {
            return await _context.Users
                .Where(u => u.Region == region)
                .ToListAsync();
        }

        public async Task<List<IrenderUser>> GetAllAsync()
        {
            return await _context.Users.ToListAsync();
        }

        public async Task<IrenderUser> CreateAsync(IrenderUser entity)
        {
            _context.Users.Add(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<IrenderUser> UpdateAsync(IrenderUser entity)
        {
            _context.Users.Update(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var entity = await _context.Users.FindAsync(id);
            if (entity != null)
            {
                _context.Users.Remove(entity);
                return await _context.SaveChangesAsync() > 0;
            }
            return false;
        }
    }

    public class UserClassifyRelRepository : IUserClassifyRelRepository
    {
        private readonly IrenderDataContext _context;

        public UserClassifyRelRepository(IrenderDataContext context)
        {
            _context = context;
        }

        public async Task<List<UserClassifyRel>> GetByUserIdAsync(string userId)
        {
            return await _context.UserClassifyRels
                .Where(ucr => ucr.UserId == userId)
                .ToListAsync();
        }

        public async Task<List<UserClassifyRel>> GetByClassifyIdAsync(int classifyId)
        {
            return await _context.UserClassifyRels
                .Where(ucr => ucr.ClassifyId == classifyId)
                .ToListAsync();
        }

        public async Task<UserClassifyRel?> GetByUserAndClassifyIdAsync(string userId, int classifyId)
        {
            return await _context.UserClassifyRels
                .FirstOrDefaultAsync(ucr => ucr.UserId == userId && ucr.ClassifyId == classifyId);
        }

        public async Task<bool> DeleteByUserIdAsync(string userId)
        {
            var relations = await _context.UserClassifyRels
                .Where(ucr => ucr.UserId == userId)
                .ToListAsync();

            if (relations.Any())
            {
                _context.UserClassifyRels.RemoveRange(relations);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<bool> DeleteByClassifyIdAsync(int classifyId)
        {
            var relations = await _context.UserClassifyRels
                .Where(ucr => ucr.ClassifyId == classifyId)
                .ToListAsync();

            if (relations.Any())
            {
                _context.UserClassifyRels.RemoveRange(relations);
                return await _context.SaveChangesAsync() > 0;
            }

            return true;
        }

        public async Task<List<UserClassifyRel>> GetAllAsync()
        {
            return await _context.UserClassifyRels.ToListAsync();
        }

        public async Task<UserClassifyRel> CreateAsync(UserClassifyRel entity)
        {
            _context.UserClassifyRels.Add(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<UserClassifyRel> UpdateAsync(UserClassifyRel entity)
        {
            _context.UserClassifyRels.Update(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> DeleteAsync(string userId, int classifyId)
        {
            var entity = await _context.UserClassifyRels
                .FirstOrDefaultAsync(ucr => ucr.UserId == userId && ucr.ClassifyId == classifyId);
            
            if (entity != null)
            {
                _context.UserClassifyRels.Remove(entity);
                return await _context.SaveChangesAsync() > 0;
            }
            return false;
        }
    }

    public class UserTagClassifyRepository : IUserTagClassifyRepository
    {
        private readonly IrenderDataContext _context;

        public UserTagClassifyRepository(IrenderDataContext context)
        {
            _context = context;
        }

        public async Task<UserTagClassify?> GetByIdAsync(int id)
        {
            return await _context.UserTagClassifies.FindAsync(id);
        }

        public async Task<UserTagClassify?> GetByNameAsync(string classifyName)
        {
            return await _context.UserTagClassifies
                .FirstOrDefaultAsync(utc => utc.ClassifyName == classifyName);
        }

        public async Task<List<UserTagClassify>> GetActiveClassifiesAsync()
        {
            return await _context.UserTagClassifies
                .Where(utc => utc.Deleted != true)
                .OrderBy(utc => utc.ClassifyName)
                .ToListAsync();
        }

        public async Task<bool> IsNameExistsAsync(string classifyName, int? excludeId = null)
        {
            var query = _context.UserTagClassifies.Where(utc => utc.ClassifyName == classifyName);
            
            if (excludeId.HasValue)
            {
                query = query.Where(utc => utc.Id != excludeId.Value);
            }
            
            return await query.AnyAsync();
        }

        public async Task<List<UserTagClassify>> GetAllAsync()
        {
            return await _context.UserTagClassifies.ToListAsync();
        }

        public async Task<UserTagClassify> CreateAsync(UserTagClassify entity)
        {
            _context.UserTagClassifies.Add(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<UserTagClassify> UpdateAsync(UserTagClassify entity)
        {
            _context.UserTagClassifies.Update(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _context.UserTagClassifies.FindAsync(id);
            if (entity != null)
            {
                _context.UserTagClassifies.Remove(entity);
                return await _context.SaveChangesAsync() > 0;
            }
            return false;
        }
    }
}