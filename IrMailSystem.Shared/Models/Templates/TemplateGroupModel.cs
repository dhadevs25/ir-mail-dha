using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Templates
{
    public class TemplateGroupModel : BaseModel
    {
        public string? TemplateGroupCode { get; set; }

        [Required]
        [MaxLength(255)]
        public string TemplateGroupName { get; set; } = null!;

        [MaxLength(1000)]
        public string? Description { get; set; }

        // Display properties
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// Create model cho TemplateGroup
    /// </summary>
    public class TemplateGroupCreateModel : BaseModel
    {
        [Required]
        [MaxLength(255)]
        public string TemplateGroupName { get; set; } = null!;

        [MaxLength(1000)]
        public string? Description { get; set; }
    }

    /// <summary>
    /// Update model cho TemplateGroup
    /// </summary>
    public class TemplateGroupUpdateModel : BaseModel
    {
        [Required]
        public new int Id { get; set; }

        [MaxLength(255)]
        public string? TemplateGroupName { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }
    }

    /// <summary>
    /// Response model cho TemplateGroup
    /// </summary>
    public class TemplateGroupResponse : BaseResModel
    {
        public string TemplateGroupCode { get; set; } = string.Empty;
        public string TemplateGroupName { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    /// <summary>
    /// Filter model cho TemplateGroup
    /// </summary>
    public class TemplateGroupFilterModel : BaseFilterModel
    {
        public string? TemplateGroupName { get; set; }
        public string? TemplateGroupCode { get; set; }
        public string? Description { get; set; }
    }
}