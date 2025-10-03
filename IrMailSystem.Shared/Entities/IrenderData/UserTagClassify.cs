using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.IrenderData;

[Table("USER_TAG_CLASSIFY")]
public class UserTagClassify
{
    [Column("Id")]
    public int Id { get; set; }

    [Column("StaffId")]
    public string? StaffId { get; set; }

    [Column("ClassifyName")]
    public string? ClassifyName { get; set; }

    [Column("CreatedAt")]
    public DateTime? CreatedAt { get; set; }

    [Column("CreatedBy")]
    public string? CreatedBy { get; set; }

    [Column("LastModifiedAt")]
    public DateTime? LastModifiedAt { get; set; }

    [Column("LastModifiedBy")]
    public string? LastModifiedBy { get; set; }

    [Column("Deleted")]
    public bool? Deleted { get; set; }

    [Column("TrackingAction")]
    public bool? TrackingAction { get; set; }

    [Column("IdentityCode")]
    public string? IdentityCode { get; set; }

    // Navigation properties
    public virtual ICollection<UserClassifyRel> UserClassifyRels { get; set; } = new List<UserClassifyRel>();
}
