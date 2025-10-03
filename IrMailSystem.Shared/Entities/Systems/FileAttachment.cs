using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.Campaigns;

namespace IrMailSystem.Shared.Entities.Systems
{
    [Table("file_attachments")]
    public partial class FileAttachment : BaseEntity
    {
        [Column("is_temporary")]
        public bool IsTemporary { get; set; }

        [Column("last_updated_at")]
        public DateTime? LastUpdatedAt { get; set; }

        [Column("file_original_name")]
        public string FileOriginalName { get; set; } = null!;

        [Column("file_name")]
        public string FileName { get; set; } = null!;

        [Column("file_path")]
        public string FilePath { get; set; } = null!;

        [Column("file_size")]
        public long FileSize { get; set; }

        [Column("file_extension")]
        public string FileExtension { get; set; } = null!;

        [Column("mine_type")]
        public string MineType { get; set; } = null!;

        [Column("file_url")]
        public string FileUrl { get; set; } = null!;

        public virtual ICollection<CampaignAttachment> CampaignAttachments { get; set; } = new List<CampaignAttachment>();
    }
}
