namespace IrMailSystem.Shared.Constants.Roles;

public static class Roles
{
    public const string Admin = "ADMIN";
    public const string Editor = "EDITOR";
    public const string Viewer = "VIEWER";
    public const string None = "NONE";

    public static readonly string[] AllRoles = { Admin, Editor, Viewer, None };
}

public static class RoleGroups
{
    public const string AdminOnly = $"{Roles.Admin}";
    public const string CanEdit = $"{Roles.Admin},{Roles.Editor}";
    public const string CanView = $"{Roles.Admin},{Roles.Editor},{Roles.Viewer}";
    public const string AllUser = $"{Roles.Admin},{Roles.Editor},{Roles.Viewer},{Roles.None}";
}