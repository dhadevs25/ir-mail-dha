using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Auth;

namespace IrMailSystem.Shared.Services.Auths
{
    public interface IAuthService
    {


        /// <summary>
        /// Đăng nhập bằng Google
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<BaseResponse<LoginResponse?>> LoginGoogleAsync(LoginGoogleRequest request);

        /// <summary>
        /// Đăng nhập
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<BaseResponse<LoginResponse?>> LoginAsync(LoginModel request);

        /// <summary>
        /// Đăng ký
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        Task<BaseResponse<bool>> RegisterAsync(RegisterModel model);

        /// <summary>
        /// Admin Đổi mật khẩu cho người dùng khác
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        Task<BaseResponse<bool>> AdminChangePasswordAsync(AdminChangePasswordModel model);

        /// <summary>
        /// Admin mở khóa tài khoản người dùng bị khóa
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="actorId"></param>
        /// <returns></returns>
        Task<BaseResponse<bool>> AdminUnlockUserAsync(int userId, int actorId);

        /// <summary>
        /// Người dùng tự đổi mật khẩu
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        Task<BaseResponse<bool>> ChangePasswordAsync(ChangePasswordModel model);

        /// <summary>
        /// Gán quyền cho user (chỉ admin)
        /// </summary>
        Task<BaseResponse<bool>> AssignRoleAsync(AssignRoleModel model);

        /// <summary>
        /// Xóa user (chỉ admin, không được xóa chính mình)
        /// </summary>
        Task<BaseResponse<bool>> DeleteUserAsync(int userId, int actorId);
    }
}