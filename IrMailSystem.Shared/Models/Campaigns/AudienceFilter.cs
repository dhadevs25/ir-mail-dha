namespace IrMailSystem.Shared.Models.Campaigns
{
    public class AudienceFilterModel
    {
        /// <summary> chỉ email hợp lệ </summary>
        public bool ValidOnly { get; set; } = true;

        /// <summary> lọc theo Group trong RecipientConfig (nếu dùng) </summary>
        public int? GroupId { get; set; }

        /// <summary> loại nguồn: to | cc | bcc (nếu muốn preview riêng) </summary>
        public string? Type { get; set; }

        /// <summary> Giới hạn số mẫu trả về để preview (server có thể cap cứng) </summary>
        public int Take { get; set; } = 100;
    }

    public class AudienceItem
    {
        public string Email { get; set; } = null!;
        public string? Source { get; set; } // imported | client
        public string? ClientId { get; set; }
    }

    public class AudiencePreviewResponse
    {
        public int Total { get; set; }
        public IEnumerable<AudienceItem> Items { get; set; } = new List<AudienceItem>();
    }
}
