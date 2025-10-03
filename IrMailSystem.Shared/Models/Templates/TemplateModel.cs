using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Templates
{
    public class TemplateModel : BaseModel
    {
        public string? TemplateCode { get; set; }

        [Required]
        [MaxLength(255)]
        public string TemplateName { get; set; } = null!;

        public int? TemplateGroupId { get; set; }

        public int? ContentId { get; set; }
        public int? LayoutId { get; set; }

        // Display properties
        public string? TemplateGroupName { get; set; }
        public string? HtmlContent { get; set; }
        public string? JsonContent { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedByName { get; set; }
        public string? UpdatedByName { get; set; }
    }

    public class TemplateFilterModel : BaseFilterModel
    {
        public string? TemplateName { get; set; }
        public string? TemplateCode { get; set; }
        public int? TemplateGroupId { get; set; }
        public int? LayoutId { get; set; }
    }

    public class TemplateCreateModel : BaseModel
    {
        [Required]
        [MaxLength(255)]
        public string TemplateName { get; set; } = null!;

        public int? TemplateGroupId { get; set; }

        public string HtmlContent { get; set; } = null!;

        public string? JsonContent { get; set; }
        public int? LayoutId { get; set; }

    }

    public class TemplateUpdateModel : BaseModel
    {
        [Required]
        public new int Id { get; set; }

        [MaxLength(255)]
        public string? TemplateName { get; set; }

        public int? TemplateGroupId { get; set; }

        public string? HtmlContent { get; set; }

        public string? JsonContent { get; set; }
        public int? LayoutId { get; set; }

    }

    /// <summary>
    /// Response model cho Template - không có sensitive data
    /// </summary>
    public class TemplateResponse : BaseResModel
    {
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public int? TemplateGroupId { get; set; }
        public string? TemplateGroupName { get; set; }
        public int? ContentId { get; set; }
        public string? HtmlContent { get; set; }
        public string? JsonContent { get; set; }
        public int? LayoutId { get; set; }

    }

    /// <summary>
    /// Model cho template preview/render
    /// </summary>
    public class TemplatePreviewModel
    {
        [Required]
        public int TemplateId { get; set; }

        public Dictionary<string, object>? Variables { get; set; }

        public string? PreviewMode { get; set; } = "html"; // html, text, json
    }

    /// <summary>
    /// Result cho template preview/render
    /// </summary>
    public class TemplatePreviewResult
    {
        public string RenderedContent { get; set; } = string.Empty;
        public string ContentType { get; set; } = "text/html";
        public List<string> UsedVariables { get; set; } = new List<string>();
        public List<string> MissingVariables { get; set; } = new List<string>();
    }
}