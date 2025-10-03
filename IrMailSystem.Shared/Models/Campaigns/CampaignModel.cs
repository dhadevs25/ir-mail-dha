using System.ComponentModel.DataAnnotations;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Models.Campaigns
{
    // Tạo mới
    public class CampaignCreateRequest : BaseModel
    {
        [Required, MaxLength(255)]
        public string CampaignName { get; set; } = null!;

        public int? CampaignCategoryId { get; set; }

        public int? ContentId { get; set; }

        public int? ToConfigId { get; set; }
        public int? CcConfigId { get; set; }
        public int? BccConfigId { get; set; }

        [MaxLength(500)]
        public string? EmailSubject { get; set; } = string.Empty;

        public bool IsScheduled { get; set; } = false;
        public DateTime? ScheduledTimeUtc { get; set; }
        [MaxLength(100)]
        public string? TimeZoneIana { get; set; }
    }

    // Cập nhật
    public class CampaignUpdateRequest : BaseModel
    {

        [Required, MaxLength(255)]
        public string CampaignName { get; set; } = null!;

        public int? CampaignCategoryId { get; set; }
        public int? ContentId { get; set; }

        public int? ToConfigId { get; set; }
        public int? CcConfigId { get; set; }
        public int? BccConfigId { get; set; }

        [MaxLength(500)]
        public string? EmailSubject { get; set; } = string.Empty;

        public bool IsScheduled { get; set; }
        public DateTime? ScheduledTimeUtc { get; set; }
        [MaxLength(100)]
        public string? TimeZoneIana { get; set; }
        public string? ScheduledJobId { get; set; }
    }

    // Thông tin trả về
    public class CampaignResponse : BaseResModel
    {
        public string CampaignCode { get; set; } = null!;
        public string CampaignName { get; set; } = null!;
        public int? CampaignCategoryId { get; set; }
        public int? ContentId { get; set; }
        public int ToConfigId { get; set; }
        public int? CcConfigId { get; set; }
        public int? BccConfigId { get; set; }
        public string EmailSubject { get; set; } = string.Empty;
        public bool IsScheduled { get; set; }
        public DateTime? ScheduledTimeUtc { get; set; }
        public string? TimeZoneIana { get; set; }
        public string? ScheduledJobId { get; set; }
        public int AttachmentsCount { get; set; }
        public DateTime? LastExecutionAtUtc { get; set; }
        public ExecutionStatus? LastExecutionStatus { get; set; }
    }

    // Filter cho trang list
    public class CampaignFilter : BaseFilterModel
    {
        public int? CategoryId { get; set; }
        public bool? IsScheduled { get; set; }
        public ExecutionStatus? LastStatus { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
    }
}
