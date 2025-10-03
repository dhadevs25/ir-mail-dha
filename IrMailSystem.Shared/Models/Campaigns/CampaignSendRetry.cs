namespace IrMailSystem.Shared.Models.Campaigns
{
    public class CampaignSendRetryCreateRequest : BaseModel
    {
        public int ExecutionDetailId { get; set; }
        public int SmtpConfigId { get; set; }
        public int AttemptNumber { get; set; }
        public DateTime TriedAtUtc { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = nameof(Constants.Enum.ExecutionStatus.Failed);
        public string? Reason { get; set; }
    }

    public class CampaignSendRetryResponse : BaseResModel
    {
        public int ExecutionDetailId { get; set; }
        public int SmtpConfigId { get; set; }
        public int AttemptNumber { get; set; }
        public DateTime TriedAtUtc { get; set; }
        public string Status { get; set; } = null!;
        public string? Reason { get; set; }
    }
}
