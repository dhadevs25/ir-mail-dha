using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.RecipientConfigs
{
    [Table("column_mapping_items")]
    public partial class ColumnMappingItemEntity : BaseEntity
    {
        [Column("column_mapping_configuration_id")]
        public int ColumnMappingConfigurationId { get; set; }

        [ForeignKey("ColumnMappingConfigurationId")]
        public virtual ColumnMappingConfigurationEntity ColumnMappingConfiguration { get; set; } = null!;

        [Column("source_column_name")]
        [MaxLength(255)]
        public string SourceColumnName { get; set; } = null!;

        [Column("target_field_name")]
        [MaxLength(100)]
        public string TargetFieldName { get; set; } = null!;

        [Column("data_type")]
        [MaxLength(50)]
        public string? DataType { get; set; }

        [Column("default_value")]
        public string? DefaultValue { get; set; }

        [Column("is_required")]
        public bool IsRequired { get; set; }

        [Column("validation_rule")]
        public string? ValidationRule { get; set; }

        [Column("transform_rule")]
        public string? TransformRule { get; set; }

        [Column("sort_order")]
        public int SortOrder { get; set; }
    }
}
