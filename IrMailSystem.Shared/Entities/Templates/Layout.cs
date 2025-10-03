using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.MailContents;

namespace IrMailSystem.Shared.Entities.Templates
{
    [Table("layouts")]
    public partial class Layout : BaseEntity
    {
        [Column("content_id")]
        public int? ContentId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Column("layout_code")]
        [MaxLength(50)]
        public string LayoutCode { get; set; } = null!;

        [Column("layout_name")]
        [Required, MaxLength(255)]
        public string LayoutName { get; set; } = null!;

        public virtual MailContent? MailContent { get; set; }

        // (Optional) Inverse nav: các template đang dùng layout này
        public virtual ICollection<Template> Templates { get; set; } = new List<Template>();
    }
}
