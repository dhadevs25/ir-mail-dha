using System.ComponentModel.DataAnnotations;
using IrMailSystem.Shared.Constants;

namespace IrMailSystem.Shared.Models.Auth
{
    public class RegisterModel
    {
        [Required(ErrorMessage = MessageCodes.Auth.UserNameRequired)]
        [MaxLength(255)]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = MessageCodes.Auth.EmailRequired)]
        [MaxLength(255)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = MessageCodes.Auth.PasswordRequired)]
        [MaxLength(64)]
        public string Password { get; set; } = string.Empty;
    }
}
