
namespace IrMailSystem.Api.Helpers
{
    public class CurrentUserInfo
    {
        public int? UserId { get; set; }
        public string? Role { get; set; } = string.Empty;
    }

    public static class HttpContextUserExtensions
    {
        public static CurrentUserInfo GetCurrentUser(this HttpContext context)
        {
            int.TryParse(context.Items["UserId"]?.ToString(), out var userId);
            return new CurrentUserInfo
            {
                UserId = userId,
                Role = context.Items["Role"]?.ToString() ?? string.Empty
            };
        }

        public static int? GetUserId(this HttpContext context)
        {
            var check = int.TryParse(context.Items["UserId"]?.ToString(), out var userId);
            return check ? userId : null;
        }
        public static string? GetRole(this HttpContext context)
        {
            return context.Items["Role"]?.ToString() ?? null;
        }
    }
}
