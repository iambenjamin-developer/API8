namespace API8.Services;

/// <summary>
/// Interfaz para operaciones de Identity
/// </summary>
public interface IIdentityService
{
    Task<string?> GetUserNameAsync(string userId);
    Task<(bool Succeeded, string UserId, IEnumerable<string> Errors)> CreateUserAsync(string userName, string email, string password);
    Task<bool> IsInRoleAsync(string userId, string role);
    Task<bool> DeleteUserAsync(string userId);
}
