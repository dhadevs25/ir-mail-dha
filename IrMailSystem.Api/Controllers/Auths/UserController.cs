using Microsoft.AspNetCore.Mvc;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Constants.Roles;
using Microsoft.AspNetCore.Authorization;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Api.Filters;
using IrMailSystem.Shared.Services.Users;
using IrMailSystem.Shared.Models.Users;

namespace IrMailSystem.Api.Controllers.Auths;

[ApiController]
[Route("api/user")]
[Produces("application/json")]
[AuthenActiveUser]

public class UserController : ControllerBase
{
    private readonly IUserService _service;
    public UserController(IUserService service)
    {
        _service = service;
    }

    /// <summary>
    /// Lấy profile của chính user đó (AllUser)
    /// </summary>
    [HttpGet("profile")]
    [Authorize(Roles = RoleGroups.AllUser)]
    [AuthenActiveUser(false)]
    public async Task<ActionResult<BaseResponse<UserResponse?>>> GetProfile()
    {
        var result = await _service.GetProfileAsync(HttpContext.GetUserId()!.Value);
        return result;
    }

    /// <summary>
    /// Lấy danh sách user với phân trang và filter (Admin only)
    /// </summary>
    [HttpGet("paging")]
    [Authorize(Roles = RoleGroups.AdminOnly)]
    public async Task<ActionResult<BaseResponse<TPaging<UserResponse>>>> GetPaging([FromQuery] UserFilterModel model)
    {
        var result = await _service.GetPagingPage(model);
        return result;
    }
        
    [HttpPut("update")]
    [Authorize(Roles = RoleGroups.AllUser)]
    public async Task<ActionResult<BaseResponse<bool>>> UpdateUser([FromBody] UserUpdate model)
    {
        model.ActorId = HttpContext.GetUserId();
        var result = await _service.UpdateUserAsync(model);
        return result;
    }
}
