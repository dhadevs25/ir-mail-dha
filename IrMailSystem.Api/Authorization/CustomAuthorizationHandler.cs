using Microsoft.AspNetCore.Authorization;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Constants;
using System.Text.Json;
using System.Net;

namespace IrMailSystem.Api.Authorization;

public class CustomAuthorizationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CustomAuthorizationMiddleware> _logger;

    public CustomAuthorizationMiddleware(RequestDelegate next, ILogger<CustomAuthorizationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Lưu lại original response body stream
        var originalBodyStream = context.Response.Body;
        var originalStatusCode = 0;
        
        try
        {
            await _next(context);
            originalStatusCode = context.Response.StatusCode;
        }
        finally
        {
            // Xử lý response khi authorization fail
            if (originalStatusCode == 401 || originalStatusCode == 403 || context.Response.StatusCode == 401 || context.Response.StatusCode == 403)
            {
                // Chỉ xử lý nếu response chưa được ghi
                if (!context.Response.HasStarted)
                {
                    // Reset response và luôn trả về status 200
                    context.Response.Body = originalBodyStream;
                    context.Response.StatusCode = 200;
                    context.Response.ContentType = "application/json";

                    BaseResponse<object> response;

                    // Kiểm tra xem user có authenticated không
                    if (!context.User.Identity?.IsAuthenticated == true)
                    {
                        response = new BaseResponse<object>
                        {
                            Success = false,
                            Message = "Bạn cần đăng nhập để truy cập tài nguyên này",
                            MessageCode = MessageCodes.Auth.Unauthorized,
                            Code = (int)HttpStatusCode.Unauthorized,
                            Data = new object()
                        };
                    }
                    else // User authenticated nhưng không có quyền
                    {
                        response = new BaseResponse<object>
                        {
                            Success = false,
                            Message = "Bạn không có quyền truy cập tài nguyên này",
                            MessageCode = MessageCodes.Auth.Forbidden,
                            Code = (int)HttpStatusCode.Forbidden,
                            Data = new object()
                        };
                    }

                    var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                    await context.Response.WriteAsync(jsonResponse);
                }
            }
        }
    }
}
