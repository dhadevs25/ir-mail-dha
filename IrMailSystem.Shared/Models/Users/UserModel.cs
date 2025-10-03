using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Users
{
    public class UserModel : BaseModel
    {
        [MaxLength(255)]
        public string? FullName { get; set; }

        [MaxLength(500)]
        public string? Avatar { get; set; }

        [MaxLength(100)]
        public string? UserName { get; set; }

        [Required]
        [MaxLength(255)]
        [EmailAddress]
        public string Email { get; set; } = null!;

        public bool Active { get; set; } = true;

        public int? RoleId { get; set; }

        [MaxLength(255)]
        public string? Password { get; set; }

        public bool RequestChangePassword { get; set; } = false;

        public DateTime? LoginLastedAt { get; set; }

        public DateTime? BlockLoginAt { get; set; }

        public int CountLoginTracking { get; set; } = 0;

        public DateTime? ActiveLastedAt { get; set; }

        // Display properties
        public string? RoleName { get; set; }
        public string? RoleCode { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedByName { get; set; }
        public string? UpdatedByName { get; set; }
    }

    public class RoleModel : BaseModel
    {
        [Required]
        [MaxLength(100)]
        public string RoleName { get; set; } = null!;

        [Required]
        [MaxLength(50)]
        public string RoleCode { get; set; } = null!;

        // Display properties
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int UserCount { get; set; } = 0;
    }

    public class UserFilterModel : BaseFilterModel
    {
        public string? Email { get; set; }
        public string? FullName { get; set; }
        public string? UserName { get; set; }
        public int? RoleId { get; set; }
        public bool? Active { get; set; }
        public DateTime? LoginFrom { get; set; }
        public DateTime? LoginTo { get; set; }
    }

    public class UserCreateModel : BaseModel
    {
        [Required]
        [MaxLength(255)]
        public string FullName { get; set; } = null!;

        [MaxLength(100)]
        public string? UserName { get; set; }

        [Required]
        [MaxLength(255)]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = null!;

        public int? RoleId { get; set; }

        public bool Active { get; set; } = true;
    }

    public class UserUpdateModel : BaseModel
    {
        [Required]
        public new int Id { get; set; }

        [MaxLength(255)]
        public string? FullName { get; set; }

        [MaxLength(100)]
        public string? UserName { get; set; }

        [MaxLength(255)]
        [EmailAddress]
        public string? Email { get; set; }

        public int? RoleId { get; set; }

        public bool? Active { get; set; }
    }
}