using System.ComponentModel.DataAnnotations;
using IrMailSystem.Shared.Constants;

namespace IrMailSystem.Shared.Models.Auth
{
    public class AdminChangePasswordModel : BaseModel
    {
        [Required(ErrorMessage = MessageCodes.Auth.UserNameRequired)]
        public int UserId { get; set; }

        [Required(ErrorMessage = MessageCodes.Auth.PasswordRequired)]
        [MaxLength(64)]
        public string Password { get; set; } = string.Empty;
    }
}
