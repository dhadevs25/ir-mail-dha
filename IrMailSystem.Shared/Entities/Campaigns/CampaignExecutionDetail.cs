using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Entities.Campaigns
{
    [Table("campaign_execution_details")]
    public partial class CampaignExecutionDetail : BaseEntity
    {
        [Column("campaign_execution_id")]
        public int CampaignExecutionId { get; set; }

        [Column("client_id")]
        public int? ClientId { get; set; }

        [Column("email"), MaxLength(320)]
        public string Email { get; set; } = null!;

        [Column("status")]
        public EmailStatus Status { get; set; }

        [Column("retry_count")]
        public int RetryCount { get; set; }

        [Column("last_tried_at")]
        public DateTime? LastTriedAt { get; set; }

        [ForeignKey("CampaignExecutionId")]
        public virtual CampaignExecution CampaignExecution { get; set; } = null!;

        public virtual ICollection<CampaignSendRetry> CampaignSendRetries { get; set; } = new List<CampaignSendRetry>();
    }
}
