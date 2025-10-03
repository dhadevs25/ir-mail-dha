using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.MailContents;

public class MailContentModel : BaseModel
{
    [Required]
    public string HtmlContent { get; set; } = string.Empty;
    public string JsonContent { get; set; } = string.Empty;
    public string? RawContent { get; set; }
    public int? TemplateId { get; set; }
    public int? LayoutId { get; set; }
    public int? CampaignId { get; set; }
    public string? TemplateName { get; set; }
    public string? LayoutName { get; set; }
    public string? CampaignName { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedByName { get; set; }
    public string? UpdatedByName { get; set; }
    public List<MailContentImageModel> Images { get; set; } = new List<MailContentImageModel>();
}

public class MailContentFilterModel : BaseFilterModel
{
    public string? HtmlContent { get; set; }
    public int? TemplateId { get; set; }
    public int? LayoutId { get; set; }
    public int? CampaignId { get; set; }
}

public class MailContentCreateModel : BaseModel
{
    [Required]
    public string HtmlContent { get; set; } = string.Empty;
    public string JsonContent { get; set; } = string.Empty;
    public string? RawContent { get; set; }
    public int? TemplateId { get; set; }
    public int? LayoutId { get; set; }
    public int? CampaignId { get; set; }
}

public class MailContentUpdateModel : BaseModel
{
    [Required]
    public new int Id { get; set; }

    public string? HtmlContent { get; set; }

    public string? JsonContent { get; set; }

    public string? RawContent { get; set; }

    public int? TemplateId { get; set; }
    public int? LayoutId { get; set; }
    public int? CampaignId { get; set; }
}

public class MailContentResponse : BaseResModel
{
    public string HtmlContent { get; set; } = string.Empty;
    public string JsonContent { get; set; } = string.Empty;
    public string? RawContent { get; set; }
    public int? TemplateId { get; set; }
    public int? LayoutId { get; set; }
    public int? CampaignId { get; set; }
    public string? TemplateName { get; set; }
    public string? LayoutName { get; set; }
    public string? CampaignName { get; set; }
    public List<MailContentImageModel> Images { get; set; } = new List<MailContentImageModel>();
}

public class MailContentPreviewModel
{
    [Required]
    public int MailContentId { get; set; }

    public Dictionary<string, object>? Variables { get; set; }

    public string? PreviewMode { get; set; } = "html"; // html, text, json
}

public class MailContentPreviewResult
{
    public string RenderedContent { get; set; } = string.Empty;
    public string ContentType { get; set; } = "text/html";
    public List<string> UsedVariables { get; set; } = new List<string>();
    public List<string> MissingVariables { get; set; } = new List<string>();
}

public class MailContentImageModel : BaseModel
{
    public int ContentId { get; set; }
    public int FileId { get; set; }
    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public string? FileType { get; set; }
    public long? FileSize { get; set; }
}
