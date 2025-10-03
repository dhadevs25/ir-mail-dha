using System.ComponentModel.DataAnnotations;
using IrMailSystem.Shared.Constants;

namespace IrMailSystem.Shared.Models.Auth
{
    public class ChangePasswordModel: BaseModel
    {
        [Required(ErrorMessage = MessageCodes.Auth.PasswordRequired)]
        [MaxLength(64)]
        public string CurrentPassword { get; set; } = null!;

        [Required(ErrorMessage = MessageCodes.Auth.PasswordRequired)]
        [MaxLength(64)]
        public string NewPassword { get; set; } = null!;
    }
}
