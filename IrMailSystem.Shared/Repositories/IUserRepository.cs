using IrMailSystem.Shared.Entities.Users;

namespace IrMailSystem.Shared.Repositories
{
    public interface IUserRepository : IGenericRepository<User>
    {
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByUserNameAsync(string userName);
        Task<List<User>> GetByRoleIdAsync(int roleId);
        Task<bool> IsEmailExistsAsync(string email, int? excludeUserId = null);
        Task<bool> IsUserNameExistsAsync(string userName, int? excludeUserId = null);
    }

    public interface IRoleRepository : IGenericRepository<Role>
    {
        Task<Role?> GetByCodeAsync(string roleCode);
        Task<bool> IsCodeExistsAsync(string roleCode, int? excludeRoleId = null);
    }
}