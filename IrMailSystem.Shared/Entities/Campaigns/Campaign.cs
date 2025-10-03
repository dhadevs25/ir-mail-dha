using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.MailContents;
using IrMailSystem.Shared.Entities.RecipientConfigs;

namespace IrMailSystem.Shared.Entities.Campaigns;

[Table("campaigns")]
public partial class Campaign : BaseEntity
{
    [Column("campaign_category_id")]
    public int? CampaignCategoryId { get; set; }

    [Column("content_id")]
    public int? ContentId { get; set; }

    [Column("to_config_id")]
    [Required]
    public int ToConfigId { get; set; }

    [Column("cc_config_id")]
    public int? CcConfigId { get; set; }

    [Column("bcc_config_id")]
    public int? BccConfigId { get; set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    [Column("campaign_code")]
    [MaxLength(50)]
    public string CampaignCode { get; set; } = null!;

    [Column("campaign_name")]
    [Required]
    [MaxLength(255)]
    public string CampaignName { get; set; } = null!;

    [Column("email_subject")]
    [MaxLength(500)]
    public string EmailSubject { get; set; } = string.Empty;

    #region Scheduling

    [Column("is_scheduled")]
    public bool IsScheduled { get; set; } = false;

    [Column("scheduled_time")]
    public DateTime? ScheduledTime { get; set; }

    [Column("scheduled_job_id")]
    public string? ScheduledJobId { get; set; }

    [Column("time_zone"), MaxLength(100)]
    public string? TimeZoneIana { get; set; }

    #endregion

    // Navigation properties
    [ForeignKey("ContentId")]
    public virtual MailContent? MailContent { get; set; }

    public virtual ICollection<CampaignAttachment> CampaignAttachments { get; set; } = new List<CampaignAttachment>();

    [ForeignKey("CampaignCategoryId")]
    public virtual CampaignCategory? CampaignCategory { get; set; }

    public virtual ICollection<CampaignExecution> CampaignExecutions { get; set; } = new List<CampaignExecution>();

    [ForeignKey("ToConfigId")]
    public virtual RecipientConfig ToConfig { get; set; } = null!;

    [ForeignKey("CcConfigId")]
    public virtual RecipientConfig? CcConfig { get; set; }

    [ForeignKey("BccConfigId")]
    public virtual RecipientConfig? BccConfig { get; set; }
}
