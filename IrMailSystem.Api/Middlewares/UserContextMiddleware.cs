using System.Security.Claims;

namespace IrMailSystem.Api.Middlewares
{
    public class UserContextMiddleware
    {
        private readonly RequestDelegate _next;
        public UserContextMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var user = context.User;
            if (user?.Identity?.IsAuthenticated == true)
            {
                context.Items["UserId"] = user.FindFirst("UserId")?.Value ?? "";
                context.Items["Role"] = user.FindFirst(ClaimTypes.Role)?.Value ?? "";
            }
            await _next(context);
        }
    }
}
