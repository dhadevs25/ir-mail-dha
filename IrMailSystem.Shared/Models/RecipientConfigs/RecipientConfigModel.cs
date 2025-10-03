using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.RecipientConfigs
{
    /// <summary>
    /// Model chính cho RecipientConfig
    /// </summary>
    public class RecipientConfigModel : BaseModel
    {
        [MaxLength(255, ErrorMessage = "ConfigName không được vượt quá 255 ký tự")]
        public string? ConfigName { get; set; }

        [Required(ErrorMessage = "ConfigType là bắt buộc")]
        [MaxLength(50, ErrorMessage = "ConfigType không được vượt quá 50 ký tự")]
        public string ConfigType { get; set; } = null!;

        [MaxLength(100, ErrorMessage = "ConfigCode không được vượt quá 100 ký tự")]
        public string? ConfigCode { get; set; }

        public bool IsBase { get; set; } = false;
    }

    /// <summary>
    /// Filter model cho RecipientConfig
    /// </summary>
    public class RecipientConfigFilterModel : BaseFilterModel
    {
        public string? ConfigName { get; set; }
        public string? ConfigType { get; set; }
        public bool? IsBase { get; set; }
        public DateTime? CreatedFrom { get; set; }
        public DateTime? CreatedTo { get; set; }
        public string? SortBy { get; set; } = "CreatedAt";
        public string? SortDirection { get; set; } = "DESC";
    }

    /// <summary>
    /// Base model cho RecipientConfig operations
    /// </summary>
    public class RecipientConfigRequestBase
    {
        [Required(ErrorMessage = "ConfigType là bắt buộc")]
        [MaxLength(50, ErrorMessage = "ConfigType không được vượt quá 50 ký tự")]
        public string ConfigType { get; set; } = null!;

        [MaxLength(255, ErrorMessage = "ConfigName không được vượt quá 255 ký tự")]
        public string? ConfigName { get; set; }

        public bool IsBase { get; set; } = false;
    }

    /// <summary>
    /// Model để tạo mới RecipientConfig
    /// </summary>
    public class CreateRecipientConfigRequest : RecipientConfigRequestBase
    {
        // No additional properties needed
    }

    /// <summary>
    /// Model để cập nhật RecipientConfig
    /// </summary>
    public class UpdateRecipientConfigRequest : RecipientConfigRequestBase
    {
        [Required(ErrorMessage = "Id là bắt buộc")]
        public int Id { get; set; }
    }

    /// <summary>
    /// Model để tìm kiếm RecipientConfig
    /// </summary>
    public class SearchRecipientConfigRequest
    {
        public string? SearchTerm { get; set; }
        public string? ConfigType { get; set; }
        public bool? IsBase { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    /// <summary>
    /// Response model cho RecipientConfig
    /// </summary>
    public class RecipientConfigResponseModel : BaseResModel
    {
        public bool IsBase { get; set; }
        public string ConfigType { get; set; } = null!;
        public string ConfigCode { get; set; } = null!;
        public string? ConfigName { get; set; }

        // Statistics
        public int ClientConfigCount { get; set; }
        public int ClientGroupConfigCount { get; set; }
        public int ImportedClientCount { get; set; }
        public int TotalClientCount { get; set; }
    }

    /// <summary>
    /// Response model cho RecipientConfig với thông tin chi tiết đầy đủ
    /// </summary>
    public class RecipientConfigDetailResponseModel : RecipientConfigResponseModel
    {
        public List<ClientConfigResponseModel> ClientConfigs { get; set; } = new List<ClientConfigResponseModel>();
        public List<ClientGroupConfigResponseModel> ClientGroupConfigs { get; set; } = new List<ClientGroupConfigResponseModel>();
        public List<ImportedClientResponseModel> ImportedClients { get; set; } = new List<ImportedClientResponseModel>();
    }

    /// <summary>
    /// Response model cho danh sách RecipientConfig với phân trang
    /// </summary>
    public class PagedRecipientConfigResponseModel : TPaging<RecipientConfigResponseModel>
    {
        // Specific properties for RecipientConfig if needed
    }

    /// <summary>
    /// Response model cho thống kê Config Types
    /// </summary>
    public class ConfigTypeStatsResponseModel
    {
        public Dictionary<string, int> ConfigTypeCounts { get; set; } = new Dictionary<string, int>();
        public int TotalConfigs { get; set; }
        public int BaseConfigs { get; set; }
        public int CustomConfigs { get; set; }
    }

    /// <summary>
    /// Model để xóa hàng loạt các bản ghi
    /// </summary>
    public class BulkDeleteRequest
    {
        [Required(ErrorMessage = "Danh sách Id là bắt buộc")]
        [MinLength(1, ErrorMessage = "Phải có ít nhất 1 Id")]
        public List<int> Ids { get; set; } = new List<int>();
    }

    /// <summary>
    /// Kết quả bulk operations - unified model
    /// </summary>
    public class BulkOperationResult
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public int TotalCount { get; set; }
        public int SuccessCount { get; set; }
        public int FailedCount { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public List<string> Warnings { get; set; } = new List<string>();
        public List<string> Duplicates { get; set; } = new List<string>();

        // Computed property
        public bool IsCompleteSuccess => FailedCount == 0;
    }
}