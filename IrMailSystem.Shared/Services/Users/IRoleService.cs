using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Users;

namespace IrMailSystem.Shared.Services.Users
{
    public interface IRoleService
    {
        Task<BaseResponse<int>> UpsertAsync(RoleModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<RoleModel?>> GetByIdAsync(int id);
        Task<BaseResponse<RoleModel?>> GetByCodeAsync(string roleCode);
        Task<BaseResponse<List<RoleModel>>> GetAllAsync();
    }
}