using System.Security.Claims;

namespace API8.Services;

/// <summary>
/// Interfaz para el servicio de generación de tokens JWT
/// </summary>
public interface IJwtTokenService
{
    string GenerateAccessToken(string userId, string userName, string email, IList<string> roles);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
}
