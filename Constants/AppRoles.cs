namespace API8.Constants;

/// <summary>
/// Roles disponibles en el sistema
/// </summary>
public static class AppRoles
{
    public const string Administrator = "Administrator";
    public const string User = "User";
    public const string Manager = "Manager";
    public const string Guest = "Guest";

    public static IReadOnlyList<string> AllRoles => new[]
    {
        Administrator,
        Manager,
        User,
        Guest
    };
}