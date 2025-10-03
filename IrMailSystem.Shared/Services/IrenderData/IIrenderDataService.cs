using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.IrenderData;

namespace IrMailSystem.Shared.Services.IrenderData
{
    public interface IIrenderDataService
    {
        Task<BaseResponse<List<IrenderDataModel>>> GetDataAsync(string query);
        Task<BaseResponse<IrenderDataModel?>> GetByIdAsync(int id);
        Task<BaseResponse<TPaging<List<IrenderDataModel>>>> GetAllAsync(BaseFilterModel filter);
    }

    public interface IIrenderUserService
    {
        Task<BaseResponse<int>> UpsertAsync(IrenderUserModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<IrenderUserModel?>> GetByIdAsync(int id);
        Task<BaseResponse<IrenderUserModel?>> GetByEmailAsync(string email);
        Task<BaseResponse<TPaging<List<IrenderUserModel>>>> GetAllAsync(BaseFilterModel filter);
    }

    public interface IUserTagClassifyService
    {
        Task<BaseResponse<int>> UpsertAsync(UserTagClassifyModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<UserTagClassifyModel?>> GetByIdAsync(int id);
        Task<BaseResponse<List<UserTagClassifyModel>>> GetAllAsync();
        Task<BaseResponse<bool>> UpdateStatusAsync(int id, bool isActive, int actorId);
    }

    public interface IUserClassifyRelService
    {
        Task<BaseResponse<int>> UpsertAsync(UserClassifyRelModel model);
        Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
        Task<BaseResponse<List<UserClassifyRelModel>>> GetByUserIdAsync(int userId);
        Task<BaseResponse<List<UserClassifyRelModel>>> GetByClassifyIdAsync(int classifyId);
    }
}