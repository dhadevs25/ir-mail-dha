using IrMailSystem.Shared.Constants.RecipentConfigs;

namespace IrMailSystem.Shared.Models.RecipientConfigs
{
    /// <summary>
    /// Constants cho RecipientConfig types
    /// </summary>
    public static class RecipientConfigTypes
    {
        public const string EMAIL_LIST = "EMAIL_LIST";
        public const string CLIENT_GROUP = "CLIENT_GROUP";
        public const string DYNAMIC_FILTER = "DYNAMIC_FILTER";
        public const string API_INTEGRATION = "API_INTEGRATION";
        public const string MANUAL_SELECTION = "MANUAL_SELECTION";

        public static readonly List<string> ALL_TYPES = new List<string>
        {
            EMAIL_LIST,
            CLIENT_GROUP,
            DYNAMIC_FILTER,
            API_INTEGRATION,
            MANUAL_SELECTION
        };

        public static bool IsValidType(string configType)
        {
            return ALL_TYPES.Contains(configType);
        }
    }

    /// <summary>
    /// Enum cho validation levels
    /// </summary>
    public enum ValidationLevel
    {
        Basic = 1,      // Chỉ validate required fields
        Standard = 2,   // Basic + format validation
        Strict = 3      // Standard + business rules
    }

    /// <summary>
    /// Model cho import settings
    /// </summary>
    public class ImportSettingsModel
    {
        public ImportFileType FileType { get; set; } = ImportFileType.Excel;
        public ValidationLevel ValidationLevel { get; set; } = ValidationLevel.Standard;
        public bool SkipDuplicates { get; set; } = true;
        public bool ValidateEmails { get; set; } = true;
        public bool AllowEmptyNames { get; set; } = true;
        public bool AutoGenerateUserName { get; set; } = false;
        public int BatchSize { get; set; } = 1000;
        public Dictionary<string, string> ColumnMappings { get; set; } = new Dictionary<string, string>();
    }

    /// <summary>
    /// Model cho export settings
    /// </summary>
    public class ExportSettingsModel
    {
        public ExportFileType Format { get; set; } = ExportFileType.Excel;
        public bool IncludeHeaders { get; set; } = true;
        public bool IncludeRawData { get; set; } = false;
        public List<string> ColumnsToExport { get; set; } = new List<string>();
        public string? FileName { get; set; }
        public Dictionary<string, string> CustomHeaders { get; set; } = new Dictionary<string, string>();
    }

    /// <summary>
    /// Model cho pagination
    /// </summary>
    public class PaginationModel
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? SortBy { get; set; }
        public string? SortDirection { get; set; } = "ASC";

        public int Skip => (Page - 1) * PageSize;
        public int Take => PageSize;

        public void Validate()
        {
            if (Page < 1) Page = 1;
            if (PageSize < 1) PageSize = 20;
            if (PageSize > 100) PageSize = 100; // Max 100 items per page
        }
    }

    /// <summary>
    /// Model cho audit information
    /// </summary>
    public class AuditInfoModel
    {
        public int? CreatedBy { get; set; }
        public string? CreatedByName { get; set; }
        public string? CreatedByEmail { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? UpdatedBy { get; set; }
        public string? UpdatedByName { get; set; }
        public string? UpdatedByEmail { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int? DeletedBy { get; set; }
        public string? DeletedByName { get; set; }
        public string? DeletedByEmail { get; set; }
        public DateTime? DeletedAt { get; set; }
    }

    /// <summary>
    /// Model cho operation result với detailed information
    /// </summary>
    public class OperationResultModel<T>
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public T? Data { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public List<string> Warnings { get; set; } = new List<string>();
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
        public TimeSpan ExecutionTime { get; set; }

        public static OperationResultModel<T> SuccessResult(T data, string? message = null)
        {
            return new OperationResultModel<T>
            {
                Success = true,
                Data = data,
                Message = message ?? "Operation completed successfully"
            };
        }

        public static OperationResultModel<T> FailureResult(string error, T? data = default)
        {
            return new OperationResultModel<T>
            {
                Success = false,
                Data = data,
                Errors = new List<string> { error }
            };
        }

        public static OperationResultModel<T> FailureResult(List<string> errors, T? data = default)
        {
            return new OperationResultModel<T>
            {
                Success = false,
                Data = data,
                Errors = errors
            };
        }
    }

    /// <summary>
    /// Model cho batch operation status
    /// </summary>
    public class BatchOperationStatusModel
    {
        public string OperationId { get; set; } = Guid.NewGuid().ToString();
        public string OperationType { get; set; } = null!;
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }
        public TimeSpan? Duration => CompletedAt?.Subtract(StartedAt);

        public int TotalItems { get; set; }
        public int ProcessedItems { get; set; }
        public int SuccessItems { get; set; }
        public int FailedItems { get; set; }

        public double ProgressPercentage => TotalItems > 0 ? (double)ProcessedItems / TotalItems * 100 : 0;
        public bool IsCompleted => CompletedAt.HasValue;
        public bool IsSuccess => IsCompleted && FailedItems == 0;

        public List<string> Errors { get; set; } = new List<string>();
        public Dictionary<string, object> AdditionalInfo { get; set; } = new Dictionary<string, object>();
    }
}