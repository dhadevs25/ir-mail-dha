using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities.Users;

namespace IrMailSystem.Shared.Repositories
{
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _dbSet
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
        }

        public async Task<User?> GetByUserNameAsync(string userName)
        {
            return await _dbSet
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserName != null && u.UserName.ToLower() == userName.ToLower());
        }

        public async Task<List<User>> GetByRoleIdAsync(int roleId)
        {
            return await _dbSet
                .Include(u => u.Role)
                .Where(u => u.RoleId == roleId)
                .ToListAsync();
        }

        public async Task<bool> IsEmailExistsAsync(string email, int? excludeUserId = null)
        {
            var query = _dbSet.Where(u => u.Email.ToLower() == email.ToLower());
            
            if (excludeUserId.HasValue)
            {
                query = query.Where(u => u.Id != excludeUserId.Value);
            }
            
            return await query.AnyAsync();
        }

        public async Task<bool> IsUserNameExistsAsync(string userName, int? excludeUserId = null)
        {
            var query = _dbSet.Where(u => u.UserName != null && u.UserName.ToLower() == userName.ToLower());
            
            if (excludeUserId.HasValue)
            {
                query = query.Where(u => u.Id != excludeUserId.Value);
            }
            
            return await query.AnyAsync();
        }

        public override async Task<User?> GetByIdAsync(int id)
        {
            return await _dbSet
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == id);
        }
    }

    public class RoleRepository : GenericRepository<Role>, IRoleRepository
    {
        public RoleRepository(IrMailSystemDbContext context) : base(context)
        {
        }

        public async Task<Role?> GetByCodeAsync(string roleCode)
        {
            return await _dbSet.FirstOrDefaultAsync(r => r.RoleCode == roleCode);
        }

        public async Task<bool> IsCodeExistsAsync(string roleCode, int? excludeRoleId = null)
        {
            var query = _dbSet.Where(r => r.RoleCode == roleCode);
            
            if (excludeRoleId.HasValue)
            {
                query = query.Where(r => r.Id != excludeRoleId.Value);
            }
            
            return await query.AnyAsync();
        }
    }
}