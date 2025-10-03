using IrMailSystem.Shared;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Serilog;

namespace IrMailSystem.Api.Middlewares;

public class UserRoleMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<UserRoleMiddleware> _logger;

    public UserRoleMiddleware(RequestDelegate next, ILogger<UserRoleMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IrMailSystemDbContext dbContext)
    {
        try
        {
            // Chỉ xử lý khi user đã được authenticate
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = context.User.FindFirst("UserId")?.Value;
                if (int.TryParse(userIdClaim, out var userId))
                {
                    // Lấy thông tin user và role từ database
                    var user = await dbContext.Users
                        .Include(u => u.Role)
                        .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted && u.Active);

                    if (user != null && user.Role != null)
                    {
                        // Thêm role claim vào context hiện tại
                        var identity = context.User.Identity as ClaimsIdentity;
                        if (identity != null)
                        {
                            // Xóa role claim cũ nếu có
                            var existingRoleClaims = identity.FindAll(ClaimTypes.Role).ToList();
                            foreach (var claim in existingRoleClaims)
                            {
                                identity.RemoveClaim(claim);
                            }

                            // Thêm role claim mới từ database
                            identity.AddClaim(new Claim(ClaimTypes.Role, user.Role.RoleCode));

                            // Thêm thông tin bổ sung
                            identity.AddClaim(new Claim("UserActive", user.Active.ToString()));
                            identity.AddClaim(new Claim("RoleName", user.Role.RoleName ?? ""));
                        }
                    }
                    else
                    {
                        // User không tồn tại hoặc bị vô hiệu hóa
                        Log.Warning("User {UserId} not found or inactive", userId);

                        // Xóa tất cả claims để Authorization middleware xử lý
                        var identity = context.User.Identity as ClaimsIdentity;
                        if (identity != null)
                        {
                            var claimsToRemove = identity.Claims.ToList();
                            foreach (var claim in claimsToRemove)
                            {
                                identity.RemoveClaim(claim);
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error in UserRoleMiddleware");
            // Tiếp tục pipeline nếu có lỗi
        }

        await _next(context);
    }
}
