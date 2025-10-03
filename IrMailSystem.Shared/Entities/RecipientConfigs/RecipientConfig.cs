using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.RecipientConfigs
{
    [Table("recipient_configs")]
    public partial class RecipientConfig : BaseEntity
    {
        [Column("is_base")]
        public bool IsBase { get; set; } = false;

        [Column("config_type")]
        [Required]
        [MaxLength(50)]
        public string ConfigType { get; set; } = null!;

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Column("config_code")]
        [MaxLength(50)]
        public string ConfigCode { get; set; } = null!;

        [Column("config_name")]
        [MaxLength(255)]
        public string? ConfigName { get; set; }

        public virtual ICollection<ClientConfig> ClientConfigs { get; set; } = new List<ClientConfig>();
        public virtual ICollection<ClientGroupConfig> ClientGroupConfigs { get; set; } = new List<ClientGroupConfig>();
        public virtual ICollection<ImportedClient> ImportedClients { get; set; } = new List<ImportedClient>();

        // Many-to-many: a recipient config can use multiple column-mapping configurations,
        // and a column-mapping configuration can be used by multiple recipient configs.
        public virtual ICollection<ColumnMappingConfigurationEntity> ColumnMappingConfigurations { get; set; } = new List<ColumnMappingConfigurationEntity>();
    }
}
