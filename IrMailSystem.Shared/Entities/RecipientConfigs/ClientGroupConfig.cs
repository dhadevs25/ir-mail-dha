using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.RecipientConfigs
{
    [Table("client_group_configs")]
    public partial class ClientGroupConfig : BaseEntity
    {
        [Column("recipient_config_id")]
        public int RecipientConfigId { get; set; }

        [Column("group_id")]
        public int GroupId { get; set; }

        [ForeignKey("RecipientConfigId")]
        public virtual RecipientConfig RecipientConfig { get; set; } = null!;
    }
}
