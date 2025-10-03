using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.RecipientConfigs
{
    // Type aliases để code clean hơn
    using PagedImportedClients = TPaging<ImportedClientResponseModel>;

    /// <summary>
    /// Model chính cho ImportedClient - inherit từ BaseModel và ClientDataBase
    /// </summary>
    public class ImportedClientModel : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [MaxLength(255, ErrorMessage = "Email không được vượt quá 255 ký tự")]
        public string Email { get; set; } = null!;

        [MaxLength(100, ErrorMessage = "UserName không được vượt quá 100 ký tự")]
        public string? UserName { get; set; }

        [MaxLength(20, ErrorMessage = "PhoneNumber không được vượt quá 20 ký tự")]
        public string? PhoneNumber { get; set; }

        [MaxLength(500, ErrorMessage = "Address không được vượt quá 500 ký tự")]
        public string? Address { get; set; }

        [MaxLength(255, ErrorMessage = "FullName không được vượt quá 255 ký tự")]
        public string? FullName { get; set; }

        [MaxLength(100, ErrorMessage = "FirstName không được vượt quá 100 ký tự")]
        public string? FirstName { get; set; }

        [MaxLength(100, ErrorMessage = "LastName không được vượt quá 100 ký tự")]
        public string? LastName { get; set; }

        [MaxLength(100, ErrorMessage = "MiddleName không được vượt quá 100 ký tự")]
        public string? MiddleName { get; set; }

        public long? Birthday { get; set; }

        [MaxLength(20, ErrorMessage = "Phone không được vượt quá 20 ký tự")]
        public string? Phone { get; set; }

        public string? RawData { get; set; }

        // Computed properties
        public DateTime? BirthdayDate => Birthday.HasValue ? DateTimeOffset.FromUnixTimeSeconds(Birthday.Value).DateTime : null;
        public string DisplayName => !string.IsNullOrEmpty(FullName) ? FullName :
                                   !string.IsNullOrEmpty(FirstName) || !string.IsNullOrEmpty(LastName) ?
                                   $"{FirstName} {MiddleName} {LastName}".Trim() :
                                   UserName ?? Email;
    }

    /// <summary>
    /// Filter model cho ImportedClient
    /// </summary>
    public class ImportedClientFilterModel : BaseFilterModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        public string? Email { get; set; }
        public string? UserName { get; set; }
        public string? FullName { get; set; }
        public string? Phone { get; set; }
        public bool? HasPhone { get; set; }
        public bool? HasFullName { get; set; }
        public bool? HasAddress { get; set; }
        public bool? IsValidEmail { get; set; }
        public DateTime? CreatedFrom { get; set; }
        public DateTime? CreatedTo { get; set; }
        public string? SortBy { get; set; } = "CreatedAt";
        public string? SortDirection { get; set; } = "DESC";
    }

    /// <summary>
    /// Model cho bulk import ImportedClient
    /// </summary>
    public class BulkImportClientRequest : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "Clients là bắt buộc")]
        [MinLength(1, ErrorMessage = "Phải có ít nhất 1 client để import")]
        public List<ImportClientData> Clients { get; set; } = new List<ImportClientData>();

        public bool SkipDuplicates { get; set; } = true;
        public bool ValidateEmails { get; set; } = true;
    }

    /// <summary>
    /// Model dữ liệu import client - inherit từ ClientDataBase để tránh duplicate
    /// </summary>
    public class ImportClientData : ImportedClientModel
    {
        // Chỉ dùng khi import từ file
        public int RowIndex { get; set; }
    }

    /// <summary>
    /// Model để tạo mới ImportedClient - inherit từ ImportClientData và RecipientConfigRequestBase
    /// </summary>
    public class CreateImportedClientRequest : ImportClientData { }

    /// <summary>
    /// Model dữ liệu export client ra file - inherit từ ClientDataBase với DateTime Birthday
    /// </summary>
    public class ExportClientData : ImportedClientModel
    {
        // Override Birthday để dùng DateTime thay vì long?
        public new DateTime? Birthday { get; set; }
        public DateTime CreatedAt { get; set; }

        // Hide base Birthday property
        private new long? BirthdayDate => base.Birthday;
    }

    /// <summary>
    /// Response model cho ImportedClient - inherit từ BaseResModel và ClientDataBase
    /// </summary>
    public class ImportedClientResponseModel : BaseResModel
    {
        public int RecipientConfigId { get; set; }
        public string? RawData { get; set; }

        // Client data properties
        public string Email { get; set; } = null!;
        public string? UserName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? FullName { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? MiddleName { get; set; }
        public long? Birthday { get; set; }
        public string? Phone { get; set; }

        // Computed properties (từ ClientDataBase)
        public DateTime? BirthdayDate => Birthday.HasValue ? DateTimeOffset.FromUnixTimeSeconds(Birthday.Value).DateTime : null;
        public string DisplayName => !string.IsNullOrEmpty(FullName) ? FullName :
                                   !string.IsNullOrEmpty(FirstName) || !string.IsNullOrEmpty(LastName) ?
                                   $"{FirstName} {MiddleName} {LastName}".Trim() :
                                   UserName ?? Email;

        // Navigation properties
        public RecipientConfigResponseModel? RecipientConfig { get; set; }
        public string? RecipientConfigName { get; set; }
    }

    /// <summary>
    /// Statistics cho ImportedClient
    /// </summary>
    public class ImportedClientStatisticsModel
    {
        public int TotalClients { get; set; }
        public int ValidEmails { get; set; }
        public int InvalidEmails { get; set; }
        public int WithPhoneNumber { get; set; }
        public int WithoutPhoneNumber { get; set; }
        public int WithFullName { get; set; }
        public int WithoutFullName { get; set; }
        public int WithAddress { get; set; }
        public int WithoutAddress { get; set; }
        public DateTime? LastImported { get; set; }
        public int TotalImportedToday { get; set; }
        public int TotalImportedThisWeek { get; set; }
        public int TotalImportedThisMonth { get; set; }

        // Validation statistics
        public double EmailValidationRate => TotalClients > 0 ? (double)ValidEmails / TotalClients * 100 : 0;
        public double PhoneCompletionRate => TotalClients > 0 ? (double)WithPhoneNumber / TotalClients * 100 : 0;
        public double FullNameCompletionRate => TotalClients > 0 ? (double)WithFullName / TotalClients * 100 : 0;
        public double AddressCompletionRate => TotalClients > 0 ? (double)WithAddress / TotalClients * 100 : 0;
    }

    /// <summary>
    /// Model kết quả bulk import ImportedClient - follow BaseResponse pattern
    /// </summary>
    public class BulkImportClientResponseModel
    {
        // Core response properties (like BaseResponse)
        public bool Success { get; set; }
        public string? Message { get; set; }
        public List<string>? Errors => Issues?.Where(i => i.Type == ImportIssueType.Error)
                                             .Select(i => i.Message).ToList();

        // Specific data properties
        public int TotalRecords { get; set; }
        public int ImportedCount { get; set; }
        public int SkippedCount { get; set; }
        public int ErrorCount { get; set; }

        public List<ImportedClientResponseModel> ImportedClients { get; set; } = new List<ImportedClientResponseModel>();
        public List<ImportClientIssueModel> Issues { get; set; } = new List<ImportClientIssueModel>();

        // Helper properties for backward compatibility
        public List<ImportClientIssueModel> Warnings => Issues.Where(i => i.Type == ImportIssueType.Warning).ToList();
    }    /// <summary>
         /// Model cho issue (lỗi/cảnh báo) trong quá trình import
         /// </summary>
    public class ImportClientIssueModel
    {
        public int RowIndex { get; set; }
        public string Email { get; set; } = null!;
        public string Message { get; set; } = null!;
        public string? RawData { get; set; }
        public ImportIssueType Type { get; set; }
    }

    /// <summary>
    /// Loại issue trong import
    /// </summary>
    public enum ImportIssueType
    {
        Error,
        Warning
    }

    /// <summary>
    /// Model để cập nhật ImportedClient - inherit từ ImportClientData và có Id
    /// </summary>
    public class UpdateImportedClientRequest : ImportClientData { }

    /// <summary>
    /// Model để xóa hàng loạt ImportedClient
    /// </summary>
    public class BulkDeleteImportedClientRequest
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "Danh sách Id là bắt buộc")]
        [MinLength(1, ErrorMessage = "Phải có ít nhất 1 Id")]
        public List<int> Ids { get; set; } = new List<int>();
    }

    /// <summary>
    /// Model validation dữ liệu import
    /// </summary>
    public class ValidateImportDataRequest : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "Data là bắt buộc")]
        public List<ImportClientData> Data { get; set; } = new List<ImportClientData>();
    }

    /// <summary>
    /// Response model cho validation import data - đơn giản hóa
    /// </summary>
    public class ValidateImportDataResponseModel
    {
        public bool IsValid { get; set; }
        public List<ImportClientData> ValidData { get; set; } = new List<ImportClientData>();
        public List<ImportClientData> InvalidData { get; set; } = new List<ImportClientData>();
        public List<ImportClientIssueModel> Issues { get; set; } = new List<ImportClientIssueModel>();
        public int TotalCount { get; set; }
        public int ValidCount { get; set; }
        public int InvalidCount { get; set; }

        // Helper properties cho backward compatibility
        public List<string> Errors => Issues.Where(i => i.Type == ImportIssueType.Error).Select(i => i.Message).ToList();
        public List<string> Warnings => Issues.Where(i => i.Type == ImportIssueType.Warning).Select(i => i.Message).ToList();
    }

    /// <summary>
    /// Model tìm kiếm ImportedClient - inherit từ BaseFilterModel và RecipientConfigRequestBase
    /// </summary>
    public class SearchImportedClientRequest : BaseFilterModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        public string? SearchTerm { get; set; }
        public bool? HasPhone { get; set; }
        public bool? HasAddress { get; set; }

        // Constructor để set defaults nếu cần
        public SearchImportedClientRequest()
        {
            PageIndex = 1;
            PageSize = 20;
        }
    }

    /// <summary>
    /// Response model cho search ImportedClient - extend TPaging
    /// </summary>
    public class SearchImportedClientResponseModel : PagedImportedClients
    {
        public int RecipientConfigId { get; set; }
        public string? SearchTerm { get; set; }
        public TimeSpan SearchDuration { get; set; }
    }
}