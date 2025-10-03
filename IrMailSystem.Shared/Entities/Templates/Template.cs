using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.MailContents;

namespace IrMailSystem.Shared.Entities.Templates
{
    [Table("templates")]
    public partial class Template : BaseEntity
    {
        [Column("template_group_id")]
        public int? TemplateGroupId { get; set; }

        [Column("layout_id")]
        public int? LayoutId { get; set; }

        [Column("content_id")]
        public int? ContentId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Column("template_code")]
        [MaxLength(50)]
        public string TemplateCode { get; set; } = null!;

        [Column("template_name")]
        [Required, MaxLength(255)]
        public string TemplateName { get; set; } = null!;

        public virtual MailContent? MailContent { get; set; }

        [ForeignKey(nameof(TemplateGroupId))]
        public virtual TemplateGroup? TemplateGroup { get; set; }

        public virtual Layout? Layout { get; set; }
    }
}
