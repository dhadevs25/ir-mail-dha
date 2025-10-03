using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.RecipientConfigs
{
    [Table("column_mapping_configurations")]
    public partial class ColumnMappingConfigurationEntity : BaseEntity
    {
        // Previously there was a RecipientConfigId FK here for a one-to-many relation.
        // Now this is a true many-to-many: a mapping can be used by multiple recipient configs.
        public virtual ICollection<RecipientConfig> RecipientConfigs { get; set; } = new List<RecipientConfig>();

        [Column("config_name")]
        [MaxLength(200)]
        public string ConfigName { get; set; } = null!;

        [Column("is_default")]
        public bool IsDefault { get; set; } = false;

        // Navigation to mapping items
        public virtual ICollection<ColumnMappingItemEntity> Mappings { get; set; } = new List<ColumnMappingItemEntity>();
    }
}
