using System.ComponentModel.DataAnnotations;
using IrMailSystem.Shared.Constants.RecipentConfigs;
using Microsoft.AspNetCore.Http;

namespace IrMailSystem.Shared.Models.RecipientConfigs
{
    /// <summary>
    /// Model cho column mapping configuration
    /// </summary>
    public class ColumnMappingConfigurationModel
    {
        public int Id { get; set; }
        public int RecipientConfigId { get; set; }
        public string ConfigName { get; set; } = string.Empty;
        public List<ColumnMappingItemModel> Mappings { get; set; } = new List<ColumnMappingItemModel>();
        public bool IsDefault { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int? UpdatedBy { get; set; }
    }

    /// <summary>
    /// Model cho từng mapping item
    /// </summary>
    public class ColumnMappingItemModel
    {
        [Required]
        public string SourceColumnName { get; set; } = string.Empty; // Tên cột trong file (CSV/Excel)

        [Required]
        public string TargetFieldName { get; set; } = string.Empty; // Tên field trong ImportClientData

        public string? DataType { get; set; } = "string"; // string, number, date, boolean
        public string? DefaultValue { get; set; }
        public bool IsRequired { get; set; }
        public string? ValidationRule { get; set; } // regex pattern hoặc rule
        public string? TransformRule { get; set; } // quy tắc transform data
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// Request model cho việc tạo/cập nhật column mapping
    /// </summary>
    public class CreateColumnMappingRequestModel
    {
        [Required]
        public int RecipientConfigId { get; set; }

        [Required]
        [StringLength(200)]
        public string ConfigName { get; set; } = string.Empty;

        public List<ColumnMappingItemModel> Mappings { get; set; } = new List<ColumnMappingItemModel>();
        public bool IsDefault { get; set; }
    }

    /// <summary>
    /// Request model cho auto-detect column mapping từ file headers
    /// </summary>
    public class AutoDetectMappingRequestModel
    {
        [Required]
        public List<string> FileHeaders { get; set; } = new List<string>();
        public int? ExistingMappingId { get; set; } // Để merge với mapping có sẵn
    }

    /// <summary>
    /// Response model cho auto-detect
    /// </summary>
    public class AutoDetectMappingResponseModel
    {
        public List<ColumnMappingItemModel> SuggestedMappings { get; set; } = new List<ColumnMappingItemModel>();
        public List<string> UnmappedHeaders { get; set; } = new List<string>();
        public double ConfidenceScore { get; set; } // Độ tin cậy của mapping (0-1)
    }

    /// <summary>
    /// Request cho việc process file với custom mapping
    /// </summary>
    public class ProcessFileWithMappingRequestModel
    {
        [Required]
        public IFormFile File { get; set; } = null!;

        [Required]
        public ImportFileType FileType { get; set; }

        public int? ColumnMappingId { get; set; } // Sử dụng mapping có sẵn
        public List<ColumnMappingItemModel>? CustomMappings { get; set; } // Hoặc mapping tùy chỉnh
        public int? RecipientConfigId { get; set; }
    }

    /// <summary>
    /// Available target fields cho mapping
    /// </summary>
    public static class ImportClientDataFieldsModel
    {
        public static readonly Dictionary<string, FieldInfoModel> AvailableFields = new()
        {
            { "Email", new FieldInfoModel { Name = "Email", DisplayName = "Email", DataType = "string", IsRequired = true, Description = "Địa chỉ email (bắt buộc)" } },
            { "UserName", new FieldInfoModel { Name = "UserName", DisplayName = "Tên đăng nhập", DataType = "string", IsRequired = false, Description = "Tên đăng nhập của user" } },
            { "PhoneNumber", new FieldInfoModel { Name = "PhoneNumber", DisplayName = "Số điện thoại", DataType = "string", IsRequired = false, Description = "Số điện thoại chính" } },
            { "Address", new FieldInfoModel { Name = "Address", DisplayName = "Địa chỉ", DataType = "string", IsRequired = false, Description = "Địa chỉ liên lạc" } },
            { "FullName", new FieldInfoModel { Name = "FullName", DisplayName = "Họ và tên", DataType = "string", IsRequired = false, Description = "Họ và tên đầy đủ" } },
            { "FirstName", new FieldInfoModel { Name = "FirstName", DisplayName = "Tên", DataType = "string", IsRequired = false, Description = "Tên" } },
            { "LastName", new FieldInfoModel { Name = "LastName", DisplayName = "Họ", DataType = "string", IsRequired = false, Description = "Họ" } },
            { "MiddleName", new FieldInfoModel { Name = "MiddleName", DisplayName = "Tên đệm", DataType = "string", IsRequired = false, Description = "Tên đệm" } },
            { "Birthday", new FieldInfoModel { Name = "Birthday", DisplayName = "Ngày sinh", DataType = "date", IsRequired = false, Description = "Ngày sinh (dd/mm/yyyy hoặc yyyy-mm-dd)" } },
            { "Phone", new FieldInfoModel { Name = "Phone", DisplayName = "Điện thoại phụ", DataType = "string", IsRequired = false, Description = "Số điện thoại phụ" } }
        };

        public static List<FieldInfoModel> GetAllFields() => AvailableFields.Values.ToList();
        public static FieldInfoModel? GetField(string fieldName) => AvailableFields.TryGetValue(fieldName, out var field) ? field : null;
    }

    /// <summary>
    /// Thông tin về field
    /// </summary>
    public class FieldInfoModel
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string DataType { get; set; } = "string";
        public bool IsRequired { get; set; }
        public string? Description { get; set; }
        public string? ValidationPattern { get; set; }
        public string? Example { get; set; }
    }
}