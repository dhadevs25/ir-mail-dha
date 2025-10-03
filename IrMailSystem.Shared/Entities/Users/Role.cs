using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.Users
{
    [Table("roles")]
    public partial class Role : BaseEntity
    {
        [Column("role_name")]
        [Required]
        [MaxLength(100)]
        public string RoleName { get; set; } = null!;

        [Column("role_code")]
        [Required]
        [MaxLength(50)]
        public string RoleCode { get; set; } = null!;

        // Navigation properties
        public virtual ICollection<User> Users { get; set; } = new List<User>();
    }
}
