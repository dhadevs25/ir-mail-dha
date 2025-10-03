using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.Templates
{
    [Table("template_groups")]
    public partial class TemplateGroup : BaseEntity
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Column("template_group_code")]
        public string TemplateGroupCode { get; set; } = null!;

        [Column("template_group_name")]
        public string TemplateGroupName { get; set; } = null!;

        [Column("template_group_description")]
        public string? TemplateGroupDescription { get; set; }

        public virtual ICollection<Template> Templates { get; set; } = new List<Template>();
    }
}
