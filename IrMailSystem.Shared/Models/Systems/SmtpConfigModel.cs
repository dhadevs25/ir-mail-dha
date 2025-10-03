using System.ComponentModel.DataAnnotations;
using IrMailSystem.Shared.Constants;
namespace IrMailSystem.Shared.Models.Systems;

/// <summary>
/// Model chính cho SMTP Config - hỗ trợ cả Create, Update và Test Connection
/// </summary>
public class SmtpConfigModel : BaseModel
{
    public string? ConfigCode { get; set; }

    [MaxLength(255, ErrorMessage = "Tên cấu hình không được vượt quá 255 ký tự")]
    public string? ConfigName { get; set; }

    [MaxLength(255, ErrorMessage = "Email không được vượt quá 255 ký tự")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string? SenderEmail { get; set; }

    [MaxLength(255, ErrorMessage = "Mật khẩu không được vượt quá 255 ký tự")]
    public string? Password { get; set; }

    [MaxLength(255, ErrorMessage = "SMTP Host không được vượt quá 255 ký tự")]
    public string? SmtpHost { get; set; }

    [Range(1, 65535, ErrorMessage = "Port phải từ 1 đến 65535")]
    public int? SmtpPort { get; set; } = 587;

    [MaxLength(50, ErrorMessage = "Giao thức bảo mật không được vượt quá 50 ký tự")]
    public string? SecurityProtocol { get; set; } = CommonConstants.SmtpConfig.SecurityProtocol.StartTls;

    [Range(1, 10, ErrorMessage = "Giới hạn thử lại từ 1 đến 10")]
    public int? RetryLimit { get; set; } = 3;

    [Range(1, 100, ErrorMessage = "Giới hạn tốc độ từ 1 đến 100")]
    public int? RateLimitPerSecond { get; set; } = 1;

    [Range(1, 1000, ErrorMessage = "Thứ tự từ 1 đến 1000")]
    public int? Order { get; set; } = 1;

    public bool? IsActive { get; set; } = true;

    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedByName { get; set; }
    public string? UpdatedByName { get; set; }
}

/// <summary>
/// Response model - KHÔNG bao gồm password vì lý do bảo mật
/// </summary>
public class SmtpConfigResponse : BaseResModel
{
    public new int Id { get; set; } // Fix compile error với new keyword
    public string ConfigName { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SmtpHost { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public string SecurityProtocol { get; set; } = CommonConstants.SmtpConfig.SecurityProtocol.None;
    public int RetryLimit { get; set; } = 0;
    public int RateLimitPerSecond { get; set; } = 0;
    public int Order { get; set; }
    public string? ConfigCode { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Model cho việc gửi test email
/// </summary>
public class SmtpTestEmailModel : BaseModel
{
    [Required(ErrorMessage = "Nội dung email là bắt buộc")]
    public string HtmlContent { get; set; } = string.Empty;

    [Required(ErrorMessage = "Danh sách email là bắt buộc")]
    [MinLength(1, ErrorMessage = "Phải có ít nhất 1 email")]
    public List<string> Emails { get; set; } = new List<string>();

    public string? Subject { get; set; } = "Test Email from IrMailSystem";

    public List<string>? AttachmentFilePaths { get; set; }
}

/// <summary>
/// Model cho việc filter SMTP configs
/// </summary>
public class SmtpConfigFilterModel : BaseFilterModel
{
    public string? ConfigName { get; set; }
    public string? SenderEmail { get; set; }
    public string? SmtpHost { get; set; }
    public bool? IsActive { get; set; }
    public string? SecurityProtocol { get; set; }
    public int? SmtpPort { get; set; }
}

/// <summary>
/// Kết quả test connection và thông tin tổng hợp
/// </summary>
public class SmtpConfigConnectionResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? ErrorDetails { get; set; }
    public TimeSpan? ResponseTime { get; set; }
    public int? TotalConfigs { get; set; }
    public int? ActiveConfigs { get; set; }
    public int? InactiveConfigs { get; set; }
}


