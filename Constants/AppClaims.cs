namespace API8.Constants;

/// <summary>
/// Claims personalizados del sistema
/// </summary>
public static class AppClaims
{
    // Permisos de usuario
    public const string CanViewReports = "CanViewReports";
    public const string CanEditUsers = "CanEditUsers";
    public const string CanDeleteUsers = "CanDeleteUsers";
    public const string CanManageRoles = "CanManageRoles";

    // Información adicional
    public const string Department = "Department";
    public const string EmployeeId = "EmployeeId";
    public const string Timezone = "Timezone";
}