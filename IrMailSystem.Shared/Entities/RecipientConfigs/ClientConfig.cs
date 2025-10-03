using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.RecipientConfigs
{
    [Table("client_configs")]
    public partial class ClientConfig : BaseEntity
    {
        [Column("recipient_config_id")]
        public int RecipientConfigId { get; set; }

        [Column("client_id")]
        public string ClientId { get; set; } = null!;

        [ForeignKey("RecipientConfigId")]
        public virtual RecipientConfig RecipientConfig { get; set; } = null!;
    }
}
