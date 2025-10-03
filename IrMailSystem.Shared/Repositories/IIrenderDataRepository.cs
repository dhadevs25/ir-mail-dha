using IrMailSystem.Shared.Entities.IrenderData;

namespace IrMailSystem.Shared.Repositories
{
    // IrenderData entities don't inherit from BaseEntity, so they need separate interfaces
    public interface IIrenderUserRepository
    {
        Task<IrenderUser?> GetByIdAsync(string id);
        Task<IrenderUser?> GetByEmailAsync(string email);
        Task<IrenderUser?> GetByUserNameAsync(string userName);
        Task<List<IrenderUser>> GetByClassifyIdAsync(int classifyId);
        Task<List<IrenderUser>> GetVerifiedUsersAsync();
        Task<List<IrenderUser>> GetByRegionAsync(string region);
        Task<List<IrenderUser>> GetAllAsync();
        Task<IrenderUser> CreateAsync(IrenderUser entity);
        Task<IrenderUser> UpdateAsync(IrenderUser entity);
        Task<bool> DeleteAsync(string id);
    }

    public interface IUserClassifyRelRepository
    {
        Task<List<UserClassifyRel>> GetByUserIdAsync(string userId);
        Task<List<UserClassifyRel>> GetByClassifyIdAsync(int classifyId);
        Task<UserClassifyRel?> GetByUserAndClassifyIdAsync(string userId, int classifyId);
        Task<bool> DeleteByUserIdAsync(string userId);
        Task<bool> DeleteByClassifyIdAsync(int classifyId);
        Task<List<UserClassifyRel>> GetAllAsync();
        Task<UserClassifyRel> CreateAsync(UserClassifyRel entity);
        Task<UserClassifyRel> UpdateAsync(UserClassifyRel entity);
        Task<bool> DeleteAsync(string userId, int classifyId);
    }

    public interface IUserTagClassifyRepository
    {
        Task<UserTagClassify?> GetByIdAsync(int id);
        Task<UserTagClassify?> GetByNameAsync(string classifyName);
        Task<List<UserTagClassify>> GetActiveClassifiesAsync();
        Task<bool> IsNameExistsAsync(string classifyName, int? excludeId = null);
        Task<List<UserTagClassify>> GetAllAsync();
        Task<UserTagClassify> CreateAsync(UserTagClassify entity);
        Task<UserTagClassify> UpdateAsync(UserTagClassify entity);
        Task<bool> DeleteAsync(int id);
    }
}