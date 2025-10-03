using Hangfire.Dashboard;

namespace IrMailSystem.Api.Filters;

public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        
        // Kiểm tra xem user đã đăng nhập chưa
        if (!httpContext.User.Identity?.IsAuthenticated == true)
        {
            return false;
        }

        // Chỉ cho phép Admin truy cập Hangfire Dashboard
        return httpContext.User.IsInRole("Admin") || httpContext.User.IsInRole("SuperAdmin");
    }
}











