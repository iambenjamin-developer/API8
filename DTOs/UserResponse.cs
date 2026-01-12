namespace API8.DTOs;

/// <summary>
/// DTO para respuestas de información de usuario
/// </summary>
public class UserResponse
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}