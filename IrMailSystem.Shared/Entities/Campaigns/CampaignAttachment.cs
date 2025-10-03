using System.ComponentModel.DataAnnotations.Schema;
using IrMailSystem.Shared.Entities.Systems;

namespace IrMailSystem.Shared.Entities.Campaigns
{
    [Table("campaign_attachments")]
    public partial class CampaignAttachment : BaseEntity
    {
        [Column("campaign_id")]
        public int CampaignId { get; set; }

        [Column("file_id")]
        public int FileId { get; set; }

        [ForeignKey("CampaignId")]
        public virtual Campaign Campaign { get; set; } = null!;

        [ForeignKey("FileId")]
        public virtual FileAttachment FileAttachment { get; set; } = null!;
    }
}
