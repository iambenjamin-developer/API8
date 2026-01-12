using System.ComponentModel.DataAnnotations;

namespace API8.DTOs;

public class ForgotPasswordRequest
{
    [Required(ErrorMessage = "El email es requerido")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    public string Email { get; set; } = string.Empty;
}
