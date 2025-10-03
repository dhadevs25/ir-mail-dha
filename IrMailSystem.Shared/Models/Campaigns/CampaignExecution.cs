using System.ComponentModel.DataAnnotations;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Models.Campaigns
{
    public class CampaignExecutionResponse : BaseResModel
    {
        public int CampaignId { get; set; }

        [MaxLength(50)]
        public string ExecutionMode { get; set; } = nameof(Constants.Enum.ExecutionMode.Immediate);

        public string? ExecutedBy { get; set; }

        public DateTime? StartTimeUtc { get; set; }
        public DateTime? EndTimeUtc { get; set; }

        [MaxLength(50)]
        public string Status { get; set; } = nameof(ExecutionStatus.Queued);

        // Stats tổng hợp (server fill)
        public int Total { get; set; }
        public int Success { get; set; }
        public int Failed { get; set; }
        public int Pending { get; set; }
        public int InProgress { get; set; }
    }

    public class CampaignExecutionFilter : BaseFilterModel
    {
        public int? CampaignId { get; set; }
        public ExecutionStatus? Status { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
    }

    public class CampaignExecutionDetailResponse : BaseResModel
    {
        public int CampaignExecutionId { get; set; }

        public string Email { get; set; } = null!;
        public string Status { get; set; } = nameof(ExecutionStatus.Queued);

        public int RetryCount { get; set; }
        public DateTime? LastTriedAtUtc { get; set; }

        public string? ClientId { get; set; } // thống nhất với hệ master
        public string? ErrorReason { get; set; }
        public string? ProviderMessageId { get; set; }
    }

    public class CampaignExecutionDetailFilter : BaseFilterModel
    {
        public int? ExecutionId { get; set; }
        public EmailStatus? Status { get; set; }
        public string? Email { get; set; }
        public DateTime? FromUtc { get; set; }
        public DateTime? ToUtc { get; set; }
    }

    public class CampaignExecutionStatsResponse
    {
        public int Total { get; set; }
        public int Success { get; set; }
        public int Failed { get; set; }
        public int Pending { get; set; }
        public int InProgress { get; set; }

        public DateTime? StartTimeUtc { get; set; }
        public DateTime? EndTimeUtc { get; set; }
        public DateTime? LastUpdatedUtc { get; set; }
        public double? PercentComplete { get; set; }
    }

    public class ExecutionLatestDetailDto
    {
        public int? DetailId { get; set; }
        public string? Email { get; set; }
        public string? Status { get; set; }
        public string? Reason { get; set; }
    }

    public class ExecutionStatusDto
    {
        public int ExecutionId { get; set; }
        public int Total { get; set; }
        public int Success { get; set; }
        public int Failed { get; set; }
        public int Pending { get; set; }
        public int InProgress { get; set; }
        public ExecutionLatestDetailDto? LatestDetail { get; set; }
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }
}
