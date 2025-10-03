using IrMailSystem.Shared.Entities.Systems;
using IrMailSystem.Shared.Repositories;
using Microsoft.EntityFrameworkCore;

namespace IrMailSystem.Shared.Repositories.Systems;

public interface IVariableRepository : IGenericRepository<Variable>
{
    Task<List<Variable>> GetByVariableScopeAsync(string scope);
    Task<Variable?> GetByVariableKeyAndScopeAsync(string key, string scope);
    Task<bool> IsVariableKeyExistsAsync(string key, string scope, int? excludeVariableId = null);
}
public class VariableRepository : GenericRepository<Variable>, IVariableRepository
{
    public VariableRepository(IrMailSystemDbContext context) : base(context)
    {
    }

    public async Task<List<Variable>> GetByVariableScopeAsync(string scope)
    {
        return await _context.Variables
            .Where(v => v.VariableScope == scope)
            .OrderBy(v => v.VariableKey)
            .ToListAsync();
    }

    public async Task<Variable?> GetByVariableKeyAndScopeAsync(string key, string scope)
    {
        return await _context.Variables
            .FirstOrDefaultAsync(v => v.VariableKey == key && v.VariableScope == scope);
    }

    public async Task<bool> IsVariableKeyExistsAsync(string key, string scope, int? excludeVariableId = null)
    {
        var query = _context.Variables.Where(v => v.VariableKey == key && v.VariableScope == scope);

        if (excludeVariableId.HasValue)
        {
            query = query.Where(v => v.Id != excludeVariableId.Value);
        }

        return await query.AnyAsync();
    }
}