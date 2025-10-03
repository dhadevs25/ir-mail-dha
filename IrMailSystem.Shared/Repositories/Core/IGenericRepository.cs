using System.Linq.Expressions;
using IrMailSystem.Shared.Entities;

namespace IrMailSystem.Shared.Repositories
{
    public interface IGenericRepository<T> where T : BaseEntity
    {
        // Basic CRUD operations
        Task<T?> GetByIdAsync(int id);
        Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> predicate);
        Task<List<T>> GetAllAsync();
        Task<List<T>> GetAllAsync(Expression<Func<T, bool>> predicate);
        Task<List<T>> GetPagedAsync(int page, int pageSize, Expression<Func<T, bool>>? predicate = null);
        
        // Insert operations
        Task<T> AddAsync(T entity);
        Task<List<T>> AddRangeAsync(List<T> entities);
        
        // Update operations
        Task<T> UpdateAsync(T entity);
        Task<List<T>> UpdateRangeAsync(List<T> entities);
        
        // Delete operations
        Task<bool> DeleteAsync(int id, int actorId);
        Task<bool> SoftDeleteAsync(int id, int actorId);
        Task<bool> DeleteRangeAsync(List<int> ids, int actorId);
        
        // Count operations
        Task<int> CountAsync();
        Task<int> CountAsync(Expression<Func<T, bool>> predicate);
        
        // Check existence
        Task<bool> ExistsAsync(int id);
        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
        
        // Save changes
        Task<int> SaveChangesAsync();
    }
}