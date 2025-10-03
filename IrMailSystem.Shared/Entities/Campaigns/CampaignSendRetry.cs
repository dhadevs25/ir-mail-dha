using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.Systems;

namespace IrMailSystem.Shared.Entities.Campaigns
{
    [Table("campaign_send_retries")]
    public partial class CampaignSendRetry : BaseEntity
    {
        [Column("execution_detail_id")]
        public int ExecutionDetailId { get; set; }

        [Column("smtp_config_id")]
        public int SmtpConfigId { get; set; }

        [Column("attempt_number")]
        public int AttemptNumber { get; set; }

        [Column("tried_at")]
        public DateTime TriedAt { get; set; }

        [Column("status")]
        public string Status { get; set; } = null!;

        [Column("reason")]
        public string? Reason { get; set; }

        [ForeignKey("ExecutionDetailId")]
        public virtual CampaignExecutionDetail ExecutionDetail { get; set; } = null!;

        [ForeignKey("SmtpConfigId")]
        public virtual SmtpConfig SmtpConfig { get; set; } = null!;
    }
}
