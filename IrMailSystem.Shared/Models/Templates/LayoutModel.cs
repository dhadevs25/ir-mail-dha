using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Templates
{
    public class LayoutModel : BaseModel
    {
        public string? LayoutCode { get; set; }

        [Required]
        [MaxLength(255)]
        public string LayoutName { get; set; } = null!;

        public int? ContentId { get; set; }

        // Display properties
        public string? HtmlContent { get; set; }
        public string? JsonContent { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedByName { get; set; }
        public string? UpdatedByName { get; set; }
    }

    /// <summary>
    /// Create model cho Layout
    /// </summary>
    public class LayoutCreateModel : BaseModel
    {
        [Required]
        [MaxLength(255)]
        public string LayoutName { get; set; } = null!;

        public string? HtmlContent { get; set; } = null!;
        public string? JsonContent { get; set; } = null!;
    }

    /// <summary>
    /// Update model cho Layout
    /// </summary>
    public class LayoutUpdateModel : BaseModel
    {
        [Required]
        public new int Id { get; set; }

        [MaxLength(255)]
        public string? LayoutName { get; set; }

        public string? HtmlContent { get; set; }
        public string? JsonContent { get; set; } = null!;

    }

    /// <summary>
    /// Response model cho Layout
    /// </summary>
    public class LayoutResponse : BaseResModel
    {
        public string LayoutCode { get; set; } = string.Empty;
        public string LayoutName { get; set; } = string.Empty;
        public int? ContentId { get; set; }
        public string? HtmlContent { get; set; }
        public string? JsonContent { get; set; } = null!;

    }

    /// <summary>
    /// Filter model cho Layout
    /// </summary>
    public class LayoutFilterModel : BaseFilterModel
    {
        public string? LayoutName { get; set; }
        public string? LayoutCode { get; set; }
    }
}