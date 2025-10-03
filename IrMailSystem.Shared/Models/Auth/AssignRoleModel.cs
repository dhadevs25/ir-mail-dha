namespace IrMailSystem.Shared.Models.Auth;

public class AssignRoleModel: BaseModel
{
    public int UserId { get; set; }
    public int RoleId { get; set; }
}