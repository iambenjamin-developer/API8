using System.ComponentModel.DataAnnotations;

namespace API8.DTOs;

/// <summary>
/// Request para renovar el access token usando el refresh token
/// </summary>
public class RefreshTokenRequest
{
    [Required(ErrorMessage = "El access token es requerido")]
    public string AccessToken { get; set; } = string.Empty;

    [Required(ErrorMessage = "El refresh token es requerido")]
    public string RefreshToken { get; set; } = string.Empty;
}