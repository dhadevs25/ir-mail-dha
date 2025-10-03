using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.Systems;

namespace IrMailSystem.Shared.Entities.MailContents
{
    [Table("mail_content_images")]
    public class MailContentImage : BaseEntity
    {
        [Column("content_id")]
        public int ContentId { get; set; }

        [Column("file_id")]
        public int FileId { get; set; }

        // Navigation properties
        [ForeignKey("ContentId")]
        public MailContent MailContent { get; set; } = null!;

        [ForeignKey("FileId")]
        public FileAttachment FileAttachment { get; set; } = null!;
    }
}
