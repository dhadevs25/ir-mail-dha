using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Constants.Enum;

namespace IrMailSystem.Shared.Entities.Campaigns
{
    [Table("campaign_executions")]
    public partial class CampaignExecution : BaseEntity
    {
        [Column("campaign_id")]
        public int CampaignId { get; set; }

        [Column("execution_mode")]
        public ExecutionMode ExecutionMode { get; set; }

        [Column("executed_by")]
        public string? ExecutedBy { get; set; }

        [Column("start_time")]
        public DateTime? StartTime { get; set; }

        [Column("end_time")]
        public DateTime? EndTime { get; set; }

        [Column("status")]
        public ExecutionStatus Status { get; set; }

        [ForeignKey("CampaignId")]
        public virtual Campaign Campaign { get; set; } = null!;

        public virtual ICollection<CampaignExecutionDetail> CampaignExecutionDetails { get; set; } = new List<CampaignExecutionDetail>();
    }
}
