using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Systems;

public class VariableModel : BaseModel
{
    [Required]
    [MaxLength(100)]
    public string VariableKey { get; set; } = null!;

    [Required]
    [MaxLength(255)]
    public string VariableName { get; set; } = null!;

    public string? VariableValue { get; set; }

    [Required]
    [MaxLength(50)]
    public string VariableScope { get; set; } = null!;

    // Display properties
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class VariableGroupModel
{
    public string VariableScope { get; set; } = null!;
    public List<VariableModel> Variables { get; set; } = new List<VariableModel>();
}

public class VariableFilterModel : BaseFilterModel
{
    public string? VariableKey { get; set; }
    public string? VariableName { get; set; }
    public string? VariableScope { get; set; }
}
