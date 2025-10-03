namespace IrMailSystem.Shared.Models.Users;

public class UserUpdate : BaseModel
{
    public string? FullName { get; set; }
    public string? Avatar { get; set; }
}