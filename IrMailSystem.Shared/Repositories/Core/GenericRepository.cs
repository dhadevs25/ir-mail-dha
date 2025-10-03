using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Entities;

namespace IrMailSystem.Shared.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
    {
        protected readonly IrMailSystemDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(IrMailSystemDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public virtual async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FindAsync(id);
        }

        public virtual async Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.FirstOrDefaultAsync(predicate);
        }

        public virtual async Task<List<T>> GetAllAsync()
        {
            return await _dbSet
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();
        }

        public virtual async Task<List<T>> GetAllAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.Where(predicate)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();
        }

        public virtual async Task<List<T>> GetPagedAsync(int page, int pageSize, Expression<Func<T, bool>>? predicate = null)
        {
            var query = _dbSet.AsQueryable();

            if (predicate != null)
            {
                query = query.Where(predicate);
            }

            // Normalize paging params to avoid negative OFFSET or zero pageSize which causes SQL errors
            var pageIndex = page <= 0 ? 1 : page;
            var pageSz = pageSize <= 0 ? 1 : pageSize;

            return await query
                .OrderByDescending(e => e.CreatedAt)
                .Skip((pageIndex - 1) * pageSz)
                .Take(pageSz)
                .ToListAsync();
        }

        public virtual async Task<T> AddAsync(T entity)
        {
            entity.CreatedAt = DateTime.UtcNow;
            await _dbSet.AddAsync(entity);
            return entity;
        }

        public virtual async Task<List<T>> AddRangeAsync(List<T> entities)
        {
            foreach (var entity in entities)
            {
                entity.CreatedAt = DateTime.UtcNow;
            }
            await _dbSet.AddRangeAsync(entities);
            return entities;
        }

        public virtual async Task<T> UpdateAsync(T entity)
        {
            entity.UpdatedAt = DateTime.UtcNow;
            _dbSet.Update(entity);
            return await Task.FromResult(entity);
        }

        public virtual async Task<List<T>> UpdateRangeAsync(List<T> entities)
        {
            foreach (var entity in entities)
            {
                entity.UpdatedAt = DateTime.UtcNow;
            }
            _dbSet.UpdateRange(entities);
            return await Task.FromResult(entities);
        }

        public virtual async Task<bool> DeleteAsync(int id, int actorId)
        {
            var entity = await GetByIdAsync(id);
            if (entity == null) return false;

            _dbSet.Remove(entity);
            return true;
        }

        public virtual async Task<bool> SoftDeleteAsync(int id, int actorId)
        {
            var entity = await GetByIdAsync(id);
            if (entity == null) return false;

            entity.IsDeleted = true;
            entity.DeletedBy = actorId;
            entity.DeletedAt = DateTime.UtcNow;

            await UpdateAsync(entity);
            return true;
        }

        public virtual async Task<bool> DeleteRangeAsync(List<int> ids, int actorId)
        {
            var entities = await _dbSet.Where(e => ids.Contains(e.Id)).ToListAsync();
            if (!entities.Any()) return false;

            foreach (var entity in entities)
            {
                entity.IsDeleted = true;
                entity.DeletedBy = actorId;
                entity.DeletedAt = DateTime.UtcNow;
            }

            await UpdateRangeAsync(entities);
            return true;
        }

        public virtual async Task<int> CountAsync()
        {
            return await _dbSet.CountAsync();
        }

        public virtual async Task<int> CountAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.CountAsync(predicate);
        }

        public virtual async Task<bool> ExistsAsync(int id)
        {
            return await _dbSet.AnyAsync(e => e.Id == id);
        }

        public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.AnyAsync(predicate);
        }

        public virtual async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }
    }
}