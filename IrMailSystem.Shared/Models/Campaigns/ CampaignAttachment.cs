namespace IrMailSystem.Shared.Models.Campaigns
{
    public class CampaignAttachmentCreateRequest : BaseModel
    {
        public int CampaignId { get; set; }
        public int FileId { get; set; }
    }

    public class CampaignAttachmentResponse : BaseResModel
    {
        public int CampaignId { get; set; }
        public int FileId { get; set; }

        public string? FileName { get; set; }
        public long? FileSize { get; set; }
        public string? MimeType { get; set; }
    }
}