using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Models.Campaigns
{
    public class CampaignExecuteRequest : BaseModel
    {
        /// <summary>Immediate | Scheduled</summary>
        public ExecutionMode Mode { get; set; } = ExecutionMode.Immediate;

        /// <summary>Nếu muốn override lịch (ví dụ send now cho campaign đang scheduled)</summary>
        public bool Force { get; set; } = false;
    }

    public class CampaignScheduleRequest : BaseModel
    {
        public bool IsScheduled { get; set; }
        /// <summary>UTC time</summary>
        public DateTime? ScheduledTimeUtc { get; set; }
        /// <summary>IANA timezone</summary>
        public string? TimeZoneIana { get; set; }
    }

    public class EnqueueExecutionRequest
    {
        public int CampaignId { get; set; }
        public ExecutionMode Mode { get; set; } = ExecutionMode.Immediate;
        /// <summary>If true, override scheduling and send immediately even when campaign is scheduled.</summary>
        public bool Force { get; set; } = false;
    }

    public class RetryExecutionRequest
    {
        public List<int>? DetailIds { get; set; }
    }

}
