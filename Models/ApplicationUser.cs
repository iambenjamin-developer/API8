using Microsoft.AspNetCore.Identity;

namespace API8.Models;

/// <summary>
/// Modelo de usuario personalizado que extiende IdentityUser
/// Puedes agregar propiedades personalizadas aquí
/// </summary>
public class ApplicationUser : IdentityUser
{
    // Propiedades personalizadas (opcional)
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // 👇 NUEVO: Para almacenar refresh tokens
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }
}