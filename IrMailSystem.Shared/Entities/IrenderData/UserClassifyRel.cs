using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.IrenderData;

[Table("USER_CLASSIFY_REL")]
public class UserClassifyRel
{
    [Column("UserId")]
    public string UserId { get; set; } = string.Empty;

    [Column("ClassifyId")]
    public int ClassifyId { get; set; }

    // Navigation properties
    public virtual IrenderUser? User { get; set; }
    public virtual UserTagClassify? Classify { get; set; }
}
