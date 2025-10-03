using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Users
{ 
    public class UserResponse : BaseResModel
    {
        public string? FullName { get; set; }
        public string? Avatar { get; set; }
        public string? UserName { get; set; }
        public string Email { get; set; } = null!;
        public bool Active { get; set; } = true;
        public int? RoleId { get; set; }
        public string? RoleName { get; set; }
        public string? RoleCode { get; set; }
        public DateTime? LoginLastedAt { get; set; }
        public DateTime? BlockLoginAt { get; set; }
        public int CountLoginTracking { get; set; }
        public DateTime? ActiveLastedAt { get; set; }
        public bool RequestChangePassword { get; set; } = false;
    }


}