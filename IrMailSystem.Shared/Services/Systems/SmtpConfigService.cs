using System.Net;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.Systems;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Systems;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Services.FileAttachments;
using AutoMapper;
using Microsoft.Extensions.Logging;
using IrMailSystem.Shared.Extensions;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Linq.Expressions;
using System.Diagnostics;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Helpers;

namespace IrMailSystem.Shared.Services.Systems;


public interface ISmtpConfigService
{
    Task<BaseResponse<int>> UpsertAsync(SmtpConfigModel model);
    Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
    Task<BaseResponse<SmtpConfigResponse>> GetByIdAsync(int id);
    Task<BaseResponse<TPaging<SmtpConfigResponse>>> GetAllAsync(SmtpConfigFilterModel filter);
    Task<BaseResponse<SmtpConfigModel>> GetActiveConfigAsync();
    Task<BaseResponse<SmtpConfigConnectionResult>> TestConnectionAsync(int configId);
    Task<BaseResponse<SmtpConfigConnectionResult>> TestConnectionAsync(SmtpConfigModel model);
    Task<BaseResponse<bool>> SendTestEmailAsync(int configId, SmtpTestEmailModel testModel);
    Task<BaseResponse<bool>> SendTestEmailAsync(SmtpTestEmailModel testModel);
}

public class SmtpConfigService : ISmtpConfigService
{
    private readonly ISmtpConfigRepository _smtpConfigRepository;
    private readonly IMapper _mapper;
    private readonly IFileAttachmentService _fileAttachmentService;

    public SmtpConfigService(
        ISmtpConfigRepository smtpConfigRepository,
        IMapper mapper,
        IFileAttachmentService fileAttachmentService)
    {
        _smtpConfigRepository = smtpConfigRepository;
        _mapper = mapper;
        _fileAttachmentService = fileAttachmentService;
    }    /// <summary>
         /// Create hoặc Update SMTP configuration
         /// </summary>
    public async Task<BaseResponse<int>> UpsertAsync(SmtpConfigModel model)
    {
        try
        {
            SharedSerilog.Information("Starting UpsertAsync for SmtpConfig. Id: {Id}, ConfigName: {ConfigName}",
                model.Id!, model.ConfigName!);

            // Validation
            var validationResult = await ValidateSmtpConfigModelAsync(model);
            if (!validationResult.Success)
            {
                return new BaseResponse<int>
                {
                    Success = false,
                    Message = validationResult.Message,
                    MessageCode = MessageCodes.Common.InvalidRequest,
                    Code = (int)HttpStatusCode.BadRequest,
                    Errors = validationResult.Errors,
                    Data = 0
                };
            }

            SmtpConfig? entity;
            bool isCreate = !model.Id.HasValue || model.Id.Value == 0;

            if (isCreate)
            {
                // Create new entity
                entity = _mapper.Map<SmtpConfig>(model);
                entity.CreatedBy = model.ActorId;
                entity = await _smtpConfigRepository.AddAsync(entity);

                SharedSerilog.Information("Created new SmtpConfig with Id: {Id}", entity.Id);
            }
            else
            {
                // Update existing entity - kiểm tra Id not null
                if (!model.Id.HasValue)
                {
                    return new BaseResponse<int>
                    {
                        Success = false,
                        Message = "ID không hợp lệ cho thao tác cập nhật",
                        MessageCode = MessageCodes.Common.InvalidRequest,
                        Code = (int)HttpStatusCode.BadRequest,
                        Data = 0
                    };
                }

                entity = await _smtpConfigRepository.GetByIdAsync(model.Id.Value);
                if (entity == null)
                {
                    return new BaseResponse<int>
                    {
                        Success = false,
                        Message = "Không tìm thấy cấu hình SMTP",
                        MessageCode = MessageCodes.Common.NotFound,
                        Code = (int)HttpStatusCode.NotFound,
                        Data = 0
                    };
                }

                // Map only non-null properties for Update
                MapUpdateFields(model, entity);
                entity.UpdatedBy = model.ActorId;
                entity = await _smtpConfigRepository.UpdateAsync(entity);

                SharedSerilog.Information("Updated SmtpConfig with Id: {Id}", entity.Id);
            }

            await _smtpConfigRepository.SaveChangesAsync();

            return new BaseResponse<int>
            {
                Success = true,
                Message = isCreate ? "Tạo cấu hình SMTP thành công" : "Cập nhật cấu hình SMTP thành công",
                MessageCode = isCreate ? MessageCodes.Common.CreateSuccess : MessageCodes.Common.UpdateSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = entity.Id
            };
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error occurred in UpsertAsync for SmtpConfig. Id: {Id}", model.Id!);
            return new BaseResponse<int>
            {
                Success = false,
                Message = "Lỗi hệ thống khi xử lý cấu hình SMTP",
                MessageCode = MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.InternalServerError,
                Data = 0
            };
        }
    }

    /// <summary>
    /// Soft delete SMTP configuration
    /// </summary>
    public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
    {
        var result = await _smtpConfigRepository.SoftDeleteAsync(id, actorId);
        if (!result)
            throw new NotFoundException("Không tìm thấy cấu hình SMTP");

        await _smtpConfigRepository.SaveChangesAsync();

        SharedSerilog.Information("Deleted SmtpConfig with Id: {Id}", id);
        return Helper.CreateSuccessResponse(true, MessageCodes.Common.DeleteSuccess, "Xóa cấu hình SMTP thành công");

    }

    // Các methods cần implement
    /// <summary>
    /// Get SMTP configuration by ID
    /// </summary>
    public async Task<BaseResponse<SmtpConfigResponse>> GetByIdAsync(int id)
    {
        var entity = await _smtpConfigRepository.GetByIdAsync(id);
        if (entity == null)
            throw new NotFoundException("Không tìm thấy cấu hình SMTP");

        var response = _mapper.Map<SmtpConfigResponse>(entity);

        return Helper.CreateSuccessResponse(response, MessageCodes.Common.GetSuccess, "Lấy chi tiết cấu hình SMTP thành công");

    }

    /// <summary>
    /// Get paginated list of SMTP configurations with filtering
    /// </summary>
    public async Task<BaseResponse<TPaging<SmtpConfigResponse>>> GetAllAsync(SmtpConfigFilterModel filter)
    {

        var totalRecords = await _smtpConfigRepository.CountAsync();
        var entities = await _smtpConfigRepository.GetPagedAsync(
            filter.PageIndex, filter.PageSize);

        var responses = _mapper.Map<List<SmtpConfigResponse>>(entities);
        var totalPages = (int)Math.Ceiling((double)totalRecords / filter.PageSize);

        return Helper.CreateSuccessResponse(new TPaging<SmtpConfigResponse>
        {
            Items = responses,
            TotalRecords = totalRecords,
            Pages = totalPages,
            TotalRecordsPerPage = responses.Count,
            PageIndex = filter.PageIndex,
            PageSize = filter.PageSize
        }, MessageCodes.Common.GetSuccess, "Lấy danh sách cấu hình SMTP thành công");


    }

    /// <summary>
    /// Get active SMTP configuration (first by order)
    /// </summary>
    public async Task<BaseResponse<SmtpConfigModel>> GetActiveConfigAsync()
    {

        var activeConfigs = await _smtpConfigRepository.GetActiveConfigsAsync();
        var activeConfig = activeConfigs.FirstOrDefault();

        if (activeConfig == null)
            throw new NotFoundException("Không tìm thấy cấu hình SMTP đang hoạt động");

        var model = _mapper.Map<SmtpConfigModel>(activeConfig);

        return Helper.CreateSuccessResponse(model, MessageCodes.Common.GetSuccess, "Lấy cấu hình SMTP đang hoạt động thành công");

    }

    public async Task<BaseResponse<SmtpConfigConnectionResult>> TestConnectionAsync(int configId)
    {
        var config = await _smtpConfigRepository.GetByIdAsync(configId);
        if (config == null)
        {
            return new BaseResponse<SmtpConfigConnectionResult>
            {
                Success = false,
                Message = "Không tìm thấy cấu hình SMTP",
                MessageCode = MessageCodes.Common.NotFound,
                Code = (int)HttpStatusCode.NotFound,
                Data = new SmtpConfigConnectionResult
                {
                    IsSuccess = false,
                    Message = "Cấu hình không tồn tại",
                    ResponseTime = TimeSpan.Zero
                }
            };
        }

        var model = _mapper.Map<SmtpConfigModel>(config);
        // Run internal test and return detailed result regardless of success
        var connectionResult = await TestSmtpConnectionInternalAsync(model);

        return new BaseResponse<SmtpConfigConnectionResult>
        {
            Success = connectionResult.IsSuccess,
            Message = connectionResult.IsSuccess ? "Kiểm tra kết nối thành công" : "Kiểm tra kết nối thất bại",
            MessageCode = connectionResult.IsSuccess ? MessageCodes.Common.GetSuccess : MessageCodes.Common.InternalError,
            Code = (int)HttpStatusCode.OK,
            Data = connectionResult
        };

    }

    public async Task<BaseResponse<SmtpConfigConnectionResult>> TestConnectionAsync(SmtpConfigModel model)
    {
        try
        {
            var connectionResult = await TestSmtpConnectionInternalAsync(model);
            return new BaseResponse<SmtpConfigConnectionResult>
            {
                Success = connectionResult.IsSuccess,
                Message = connectionResult.IsSuccess ? "Kiểm tra kết nối thành công" : "Kiểm tra kết nối thất bại",
                MessageCode = connectionResult.IsSuccess ? MessageCodes.Common.GetSuccess : MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.OK,
                Data = connectionResult
            };
        }
        catch (Exception ex)
        {
            // Unexpected exception - return as structured failure
            SharedSerilog.Error(ex, "Unexpected error during SMTP connection test");
            return new BaseResponse<SmtpConfigConnectionResult>
            {
                Success = false,
                Message = "Lỗi khi kiểm tra kết nối SMTP",
                MessageCode = MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.InternalServerError,
                Data = new SmtpConfigConnectionResult
                {
                    IsSuccess = false,
                    Message = "Lỗi khi kiểm tra kết nối SMTP",
                    ErrorDetails = ex.ToString(),
                    ResponseTime = null
                }
            };
        }
    }
    public async Task<BaseResponse<bool>> SendTestEmailAsync(int configId, SmtpTestEmailModel testModel)
    {
        var config = await _smtpConfigRepository.GetByIdAsync(configId);
        if (config == null)
        {
            return new BaseResponse<bool>
            {
                Success = false,
                Message = "Không tìm thấy cấu hình SMTP",
                MessageCode = MessageCodes.Common.NotFound,
                Code = (int)HttpStatusCode.NotFound,
                Data = false
            };
        }

        // Convert to model
        var configModel = _mapper.Map<SmtpConfigModel>(config);

        // Send test emails
        var (success, message, errorDetails) = await SendTestEmailInternalAsync(configModel, testModel);

        return new BaseResponse<bool>
        {
            Success = success,
            Message = message,
            MessageCode = success ? MessageCodes.Common.GetSuccess : MessageCodes.Common.InternalError,
            Code = (int)HttpStatusCode.OK,
            Data = success,
            Errors = errorDetails != null ? new List<string> { errorDetails } : null
        };
    }


    public async Task<BaseResponse<bool>> SendTestEmailAsync(SmtpTestEmailModel testModel)
    {
        // Get active SMTP config
        var activeConfigResponse = await GetActiveConfigAsync();
        if (!activeConfigResponse.Success || activeConfigResponse.Data == null)
            throw new NotFoundException("Không tìm thấy cấu hình SMTP đang hoạt động");

        // Send test emails using active config
        var (success, message, errorDetails) = await SendTestEmailInternalAsync(activeConfigResponse.Data, testModel);

        return new BaseResponse<bool>
        {
            Success = success,
            Message = message,
            MessageCode = success ? MessageCodes.Common.GetSuccess : MessageCodes.Common.InternalError,
            Code = (int)HttpStatusCode.OK,
            Data = success,
            Errors = errorDetails != null ? new List<string> { errorDetails } : null
        };
    }


    // Helper methods
    private async Task<SmtpConfigConnectionResult> TestSmtpConnectionInternalAsync(SmtpConfigModel model)
    {
        var stopwatch = Stopwatch.StartNew();
        using var client = new SmtpClient();

        try
        {
            // Configure security protocol
            SecureSocketOptions secureSocketOptions = SecureSocketOptions.Auto;
            if (!string.IsNullOrWhiteSpace(model.SecurityProtocol))
            {
                secureSocketOptions = model.SecurityProtocol.ToLower() switch
                {
                    "ssl" => SecureSocketOptions.SslOnConnect,
                    "tls" => SecureSocketOptions.StartTls,
                    "none" => SecureSocketOptions.None,
                    _ => SecureSocketOptions.Auto
                };
            }

            // Set timeout (optional)
            client.Timeout = 30000; // 30 seconds

            SharedSerilog.Information("Attempting to connect to SMTP server: {Host}:{Port}", model.SmtpHost ?? string.Empty, model.SmtpPort ?? 0);

            // Connect to SMTP server
            await client.ConnectAsync(model.SmtpHost, model.SmtpPort ?? 587, secureSocketOptions);

            // Authenticate
            await client.AuthenticateAsync(model.SenderEmail, model.Password);

            // Disconnect
            await client.DisconnectAsync(true);

            stopwatch.Stop();

            SharedSerilog.Information("SMTP connection test successful in {ResponseTime}ms", stopwatch.ElapsedMilliseconds);

            return new SmtpConfigConnectionResult
            {
                IsSuccess = true,
                Message = "Kết nối SMTP thành công",
                ResponseTime = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            // Build a friendly message depending on exception type
            var exType = ex.GetType().Name;
            string friendly;
            if (exType.Contains("Authentication") || exType.Contains("Sasl"))
                friendly = "Xác thực thất bại - kiểm tra email/mật khẩu";
            else if (exType.Contains("Timeout"))
                friendly = "Kết nối đến SMTP timeout";
            else if (exType.Contains("Socket") || exType.Contains("SocketException"))
                friendly = "Lỗi mạng khi kết nối tới SMTP";
            else if (exType.Contains("Smtp") || exType.Contains("Protocol"))
                friendly = "Lỗi giao thức SMTP";
            else
                friendly = "Lỗi không xác định khi kết nối SMTP";

            SharedSerilog.Warning(ex, "SMTP connection test failed: {Reason}", friendly);

            return new SmtpConfigConnectionResult
            {
                IsSuccess = false,
                Message = friendly,
                ErrorDetails = ex.ToString(),
                ResponseTime = stopwatch.Elapsed
            };
        }
    }

    private async Task<(bool Success, string Message, string? ErrorDetails)> SendTestEmailInternalAsync(
        SmtpConfigModel config, SmtpTestEmailModel testModel)
    {
        using var client = new SmtpClient();

        // Configure security protocol
        SecureSocketOptions secureSocketOptions = SecureSocketOptions.Auto;
        if (!string.IsNullOrWhiteSpace(config.SecurityProtocol))
        {
            secureSocketOptions = config.SecurityProtocol.ToLower() switch
            {
                "ssl" => SecureSocketOptions.SslOnConnect,
                "tls" => SecureSocketOptions.StartTls,
                "none" => SecureSocketOptions.None,
                _ => SecureSocketOptions.Auto
            };
        }

        // Connect and authenticate
        await client.ConnectAsync(config.SmtpHost, config.SmtpPort ?? 587, secureSocketOptions);
        await client.AuthenticateAsync(config.SenderEmail, config.Password);

        // Send emails to all recipients
        var sentCount = 0;
        var errors = new List<string>();

        foreach (var email in testModel.Emails)
        {
            try
            {
                // Create message
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(config.SenderEmail, config.SenderEmail));
                message.To.Add(new MailboxAddress(email, email));
                message.Subject = testModel.Subject ?? "Test Email từ IrMail System";

                var builder = new BodyBuilder();
                builder.TextBody = testModel.HtmlContent;
                builder.HtmlBody = testModel.HtmlContent;

                message.Body = builder.ToMessageBody();

                // Send message
                await client.SendAsync(message);
                sentCount++;

                SharedSerilog.Information("Test email sent successfully to {Email}", email);
            }
            catch (Exception emailEx)
            {
                var errorMsg = $"Failed to send to {email}: {emailEx.Message}";
                errors.Add(errorMsg);
                SharedSerilog.Warning(emailEx, "Failed to send test email to {Email}", email);
                SharedSerilog.Warning(emailEx.Message);
            }
        }

        await client.DisconnectAsync(true);

        if (sentCount > 0)
        {
            var message = sentCount == testModel.Emails.Count
                ? $"Gửi thành công {sentCount}/{testModel.Emails.Count} email test"
                : $"Gửi thành công {sentCount}/{testModel.Emails.Count} email test. Có lỗi: {string.Join(", ", errors)}";

            return (true, message, errors.Any() ? string.Join("; ", errors) : null);
        }
        else
        {
            return (false, "Không gửi được email nào", string.Join("; ", errors));
        }
    }

    private async Task<(bool Success, string Message, List<string>? Errors)> ValidateSmtpConfigModelAsync(SmtpConfigModel model)
    {
        var errors = new List<string>();

        // Required field validation for Create
        bool isCreate = !model.Id.HasValue || model.Id.Value == 0;
        if (isCreate)
        {
            if (string.IsNullOrWhiteSpace(model.ConfigName))
                errors.Add("Tên cấu hình là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.SenderEmail))
                errors.Add("Email người gửi là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.Password))
                errors.Add("Mật khẩu là bắt buộc");

            if (string.IsNullOrWhiteSpace(model.SmtpHost))
                errors.Add("SMTP Host là bắt buộc");
        }

        // Check for duplicate sender email
        if (!string.IsNullOrWhiteSpace(model.SenderEmail))
        {
            var isDuplicate = await _smtpConfigRepository.IsSenderEmailExistsAsync(model.SenderEmail, model.Id);
            if (isDuplicate)
                errors.Add("Email người gửi đã được sử dụng trong cấu hình khác");
        }

        if (errors.Any())
        {
            return (false, "Dữ liệu không hợp lệ", errors);
        }

        return (true, "Validation passed", null);
    }

    private void MapUpdateFields(SmtpConfigModel model, SmtpConfig entity)
    {
        if (!string.IsNullOrWhiteSpace(model.ConfigName))
            entity.ConfigName = model.ConfigName;

        if (!string.IsNullOrWhiteSpace(model.SenderEmail))
            entity.SenderEmail = model.SenderEmail;

        if (!string.IsNullOrWhiteSpace(model.Password))
            entity.Password = model.Password;

        if (!string.IsNullOrWhiteSpace(model.SmtpHost))
            entity.SmtpHost = model.SmtpHost;

        if (model.SmtpPort.HasValue)
            entity.SmtpPort = model.SmtpPort.Value;

        if (!string.IsNullOrWhiteSpace(model.SecurityProtocol))
            entity.SecurityProtocol = model.SecurityProtocol;

        if (model.RetryLimit.HasValue)
            entity.RetryLimit = model.RetryLimit.Value;

        if (model.RateLimitPerSecond.HasValue)
            entity.RateLimitPerSecond = model.RateLimitPerSecond.Value;

        if (model.Order.HasValue)
            entity.Order = model.Order.Value;

        if (model.IsActive.HasValue)
            entity.IsActive = model.IsActive.Value;
    }
}
