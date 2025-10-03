using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.Users
{
    [Table("users")]
    public partial class User : BaseEntity
    {
        [Column("full_name")]
        [MaxLength(255)]
        public string? FullName { get; set; }

        [Column("avatar")]
        [MaxLength(500)]
        public string? Avatar { get; set; }

        [Column("user_name")]
        [MaxLength(100)]
        public string? UserName { get; set; }

        [Column("email")]
        [Required]
        [MaxLength(255)]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Column("active")]
        public bool Active { get; set; } = true;

        [Column("role_id")]
        public int? RoleId { get; set; }

        [Column("password")]
        [MaxLength(255)]
        public string? Password { get; set; }

        [Column("request_change_password")]
        public bool RequestChangePassword { get; set; } = false;

        [Column("login_lasted_at")]
        public DateTime? LoginLastedAt { get; set; }

        [Column("block_login_at")]
        public DateTime? BlockLoginAt { get; set; }

        [Column("count_login_tracking")]
        public int CountLoginTracking { get; set; } = 0;

        [Column("active_lasted_at")]
        public DateTime? ActiveLastedAt { get; set; }

        // Navigation properties
        [ForeignKey("RoleId")]
        public virtual Role? Role { get; set; }
    }
}
