using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.Campaigns
{
    [Table("campaign_categories")]
    public partial class CampaignCategory : BaseEntity
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Column("category_code")]
        [MaxLength(50)]
        public string CategoryCode { get; set; } = null!;

        [Column("category_name")]
        [Required]
        [MaxLength(255)]
        public string CategoryName { get; set; } = null!;

        [Column("category_description")]
        [MaxLength(1000)]
        public string? CategoryDescription { get; set; }

        // Navigation properties
        public virtual ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
    }
}
