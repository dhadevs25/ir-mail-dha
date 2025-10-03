using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities;

public abstract class BaseEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("is_deleted")]
    public bool IsDeleted { get; set; } = false;
    
    [Column("created_by")]
    public int? CreatedBy { get; set; }
    
    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Column("updated_by")]
    public int? UpdatedBy { get; set; }
    
    [Column("updated_at")]
    public DateTime? UpdatedAt { get; set; }
    
    [Column("deleted_by")]
    public int? DeletedBy { get; set; }
    
    [Column("deleted_at")]
    public DateTime? DeletedAt { get; set; }
}

