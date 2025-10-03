using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Constants;

namespace IrMailSystem.Shared.Entities.Systems
{
    [Table("smtp_configs")]
    public partial class SmtpConfig : BaseEntity
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Column("config_code")]
        [MaxLength(50)]
        public string ConfigCode { get; set; } = null!;

        [Column("config_name")]
        [Required]
        [MaxLength(255)]
        public string ConfigName { get; set; } = null!;

        [Column("sender_email")]
        [Required]
        [MaxLength(255)]
        [EmailAddress]
        public string SenderEmail { get; set; } = null!;

        [Column("password")]
        [Required]
        [MaxLength(255)]
        public string Password { get; set; } = null!;

        [Column("smtp_host")]
        [Required]
        [MaxLength(255)]
        public string SmtpHost { get; set; } = null!;

        [Column("smtp_port")]
        [Range(1, 65535)]
        public int SmtpPort { get; set; }

        [Column("security_protocol")]
        [Required]
        [MaxLength(50)]
        public string SecurityProtocol { get; set; } = CommonConstants.SmtpConfig.SecurityProtocol.Tls;

        [Column("retry_limit")]
        [Range(0, 10)]
        public int RetryLimit { get; set; }

        [Column("rate_limit_per_second")]
        [Range(1, 1000)]
        public int RateLimitPerSecond { get; set; }

        [Column("order")]
        public int Order { get; set; }

        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<CampaignSendRetry> CampaignSendRetries { get; set; } = new List<CampaignSendRetry>();
    }
}
