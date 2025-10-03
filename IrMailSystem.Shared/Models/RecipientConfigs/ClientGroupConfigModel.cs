using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.RecipientConfigs
{

    public class ClientGroupConfigModel : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "GroupId là bắt buộc")]
        public int GroupId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedByName { get; set; }
    }

    public class ClientGroupConfigFilterModel : BaseFilterModel
    {
        public int? RecipientConfigId { get; set; }
        public int? GroupId { get; set; }
    }

    public class CreateClientGroupConfigRequest : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "GroupId là bắt buộc")]
        public int GroupId { get; set; }
    }

    public class BulkCreateClientGroupConfigRequest : BaseModel
    {
        [Required(ErrorMessage = "RecipientConfigId là bắt buộc")]
        public int RecipientConfigId { get; set; }

        [Required(ErrorMessage = "GroupIds là bắt buộc")]
        [MinLength(1, ErrorMessage = "Phải có ít nhất 1 GroupId")]
        public List<int> GroupIds { get; set; } = new List<int>();
    }

    public class ClientGroupConfigResponseModel : BaseResModel
    {
        public int RecipientConfigId { get; set; }
        public int GroupId { get; set; }
        public RecipientConfigResponseModel? RecipientConfig { get; set; }
    }
}