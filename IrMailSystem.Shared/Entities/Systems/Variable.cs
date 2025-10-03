using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.Systems
{
    [Table("variables")]
    public partial class Variable : BaseEntity
    {
        [Column("variable_key")]
        [Required]
        [MaxLength(100)]
        public string VariableKey { get; set; } = null!;

        [Column("variable_name")]
        [Required]
        [MaxLength(255)]
        public string VariableName { get; set; } = null!;

        [Column("variable_value")]
        public string? VariableValue { get; set; }

        [Column("variable_scope")]
        [Required]
        [MaxLength(50)]
        public string VariableScope { get; set; } = null!;
    }
}
