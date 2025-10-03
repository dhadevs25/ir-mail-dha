using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models.Auth;
using IrMailSystem.Shared.Services.Auths;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Constants.Roles;
using Microsoft.AspNetCore.Authorization;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Api.Filters;

namespace IrMailSystem.Api.Controllers.Auths;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Login user
    /// </summary>
    [HttpPost("login")]
    [AuthenActiveUser(false)]
    public async Task<ActionResult<BaseResponse<LoginResponse?>>> Login([FromBody] LoginModel model)
    {
        var result = await _authService.LoginAsync(model);
        return result;
    }

    /// <summary>
    /// Login with Google
    /// </summary>
    [HttpPost("google")]
    [AuthenActiveUser(false)]
    public async Task<ActionResult<BaseResponse<LoginResponse?>>> LoginGoogle([FromBody] LoginGoogleRequest request)
    {
        var result = await _authService.LoginGoogleAsync(request);
        return result;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    [HttpPost("register")]
    [AuthenActiveUser(false)]
    public async Task<ActionResult<BaseResponse<bool>>> Register([FromBody] RegisterModel model)
    {
        var result = await _authService.RegisterAsync(model);
        return result;
    }

    /// <summary>
    /// Admin change password
    /// </summary>
    [HttpPost("admin/change-password")]
    [Authorize(Roles = RoleGroups.AdminOnly)]
    [AuthenActiveUser]
    public async Task<ActionResult<BaseResponse<bool>>> AdminChangePassword([FromBody] AdminChangePasswordModel model)
    {
        model.ActorId = HttpContext.GetUserId();
        var result = await _authService.AdminChangePasswordAsync(model);
        return result;
    }

    /// <summary>
    /// Admin unlock user
    /// </summary>
    [HttpPut("admin/unlock-user/{userId}")]
    [Authorize(Roles = RoleGroups.AdminOnly)]
    [AuthenActiveUser]
    public async Task<ActionResult<BaseResponse<bool>>> AdminUnlockUser(int userId)
    {
        var result = await _authService.AdminUnlockUserAsync(userId, HttpContext.GetUserId()!.Value);
        return result;
    }

    /// <summary>
    /// Change password for the logged-in user
    /// </summary>
    [HttpPost("user/change-password")]
    [Authorize]
    public async Task<ActionResult<BaseResponse<bool>>> ChangePassword([FromBody] ChangePasswordModel model)
    {
        model.ActorId = HttpContext.GetUserId();
        var result = await _authService.ChangePasswordAsync(model);
        return result;
    }

    /// <summary>
    /// Assign a role to a user
    /// </summary>
    [HttpPost("admin/assign-role")]
    [Authorize(Roles = RoleGroups.AdminOnly)]
    [AuthenActiveUser]
    public async Task<ActionResult<BaseResponse<bool>>> AssignRole([FromBody] AssignRoleModel model)
    {
        model.ActorId = HttpContext.GetUserId();
        var result = await _authService.AssignRoleAsync(model);
        return result;
    }

    /// <summary>
    /// Get the details of the logged-in user
    /// </summary>
    [HttpDelete("admin/delete-user/{userId}")]
    [Authorize(Roles = RoleGroups.AdminOnly)]
    [AuthenActiveUser]
    public async Task<ActionResult<BaseResponse<bool>>> DeleteUser(int userId)
    {
        var actorId = HttpContext.GetUserId();
        var result = await _authService.DeleteUserAsync(userId, actorId!.Value);
        return result;
    }
}
