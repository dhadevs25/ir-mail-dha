using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.Campaigns;
using IrMailSystem.Shared.Entities.Templates;

namespace IrMailSystem.Shared.Entities.MailContents
{
    [Table("mail_contents")]
    public class MailContent : BaseEntity
    {
        [Column("html_content")]
        [Required]
        public string HtmlContent { get; set; } = string.Empty;

        [Column("json_content")]
        public string JsonContent { get; set; } = string.Empty;

        [Column("raw_content")]
        public string? RawContent { get; set; }

        // Foreign keys
        [Column("template_id")]
        public int? TemplateId { get; set; }

        [Column("layout_id")]
        public int? LayoutId { get; set; }


        // Navigation properties
        public virtual ICollection<MailContentImage> MailContentImages { get; set; } = new List<MailContentImage>();

        public virtual Template? Template { get; set; }

        public virtual Layout? Layout { get; set; }

        // Removed CampaignId to make MailContent reusable across multiple Campaigns.
    }
}
