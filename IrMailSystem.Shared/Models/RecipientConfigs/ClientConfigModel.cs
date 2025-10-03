using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.RecipientConfigs
{
    public class ClientConfigModel : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "ClientId là bắt buộc")]
        [MaxLength(255, ErrorMessage = "ClientId không được vượt quá 255 ký tự")]
        public string ClientId { get; set; } = null!;
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedByName { get; set; }
    }


    public class ClientConfigFilterModel : BaseFilterModel
    {
        public int? RecipientConfigId { get; set; }
        public string? ClientId { get; set; }
    }

    public class CreateClientConfigRequest : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "ClientId là bắt buộc")]
        [MaxLength(255, ErrorMessage = "ClientId không được vượt quá 255 ký tự")]
        public string ClientId { get; set; } = null!;
    }

    public class BulkCreateClientConfigRequest : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "ClientIds là bắt buộc")]
        [MinLength(1, ErrorMessage = "Phải có ít nhất 1 ClientId")]
        public List<string> ClientIds { get; set; } = new List<string>();
    }

    public class ClientConfigResponseModel : BaseResModel
    {
        public int RecipientConfigId { get; set; }
        public string ClientId { get; set; } = null!;

        public RecipientConfigResponseModel? RecipientConfig { get; set; }
    }
}