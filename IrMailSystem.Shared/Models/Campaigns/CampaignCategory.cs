using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Campaigns
{
    public class CampaignCategoryCreateRequest : BaseModel
    {
        [Required, MaxLength(255)]
        public string CategoryName { get; set; } = null!;

        [MaxLength(1000)]
        public string? CategoryDescription { get; set; }
    }

    public class CampaignCategoryUpdateRequest : BaseModel
    {

        [Required, MaxLength(255)]
        public string CategoryName { get; set; } = null!;

        [MaxLength(1000)]
        public string? CategoryDescription { get; set; }
    }

    public class CampaignCategoryResponse : BaseResModel
    {
        public string CategoryCode { get; set; } = null!;
        public string CategoryName { get; set; } = null!;
        public string? CategoryDescription { get; set; }
    }

    public class CampaignCategoryFilter : BaseFilterModel { }
}

