using System.Net;
using System.Text.Json;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Constants;
using Serilog;
using IrMailSystem.Shared.Exceptions;

namespace IrMailSystem.Api.Middlewares
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IWebHostEnvironment _env;

        public GlobalExceptionMiddleware(RequestDelegate next, IWebHostEnvironment env)
        {
            _next = next;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (BusinessException bex)
            {
                // Business exceptions are expected domain errors; log less verbosely and return mapped response
                Log.Warning("BusinessException handled: {MessageCode} {Message} CorrelationId:{CorrelationId}", bex.MessageCode, bex.Message, context.TraceIdentifier);
                await WriteResponseAsync(context, (int)bex.StatusCode, bex.MessageCode, bex.Message, bex.Details, hideDetailsForServerError: false);
            }
            catch (Exception originalEx)
            {
                var path = context.Request.Path;
                var method = context.Request.Method;
                var correlationId = context.TraceIdentifier;
                Log.Error(originalEx, "Unhandled exception for {Method} {Path} CorrelationId:{CorrelationId}", method, path, correlationId, originalEx.Message);

                await WriteResponseAsync(context, (int)System.Net.HttpStatusCode.InternalServerError, MessageCodes.Common.InternalError, null, null, hideDetailsForServerError: true);
            }
        }



        private async Task WriteResponseAsync(HttpContext context, int statusCode, string messageCode, string? message, object? data, bool hideDetailsForServerError, bool isValidation = false)
        {
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            object payloadData = data ?? new { };
            if (payloadData == null)
                payloadData = new { };

            if (payloadData == null && isValidation)
                payloadData = new { errors = new[] { message } };

            if (hideDetailsForServerError && !_env.IsDevelopment() && statusCode >= 500)
            {
                message = "Đã có lỗi xảy ra trong hệ thống";
                payloadData = new { correlationId = context.TraceIdentifier };
            }

            // Always include correlationId and detail wrapper to keep response shape consistent
            var responsePayload = new { correlationId = context.TraceIdentifier, detail = payloadData };

            var response = new BaseResponse<object>
            {
                Success = false,
                Message = message ?? "Đã có lỗi xảy ra trong hệ thống",
                MessageCode = messageCode,
                Code = statusCode,
                Data = responsePayload
            };

            var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(jsonResponse);
        }
    }
}
