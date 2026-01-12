using System.ComponentModel.DataAnnotations;

namespace API8.DTOs;

public class AddClaimRequest
{
    [Required(ErrorMessage = "El ID de usuario es requerido")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tipo de claim es requerido")]
    public string ClaimType { get; set; } = string.Empty;

    [Required(ErrorMessage = "El valor del claim es requerido")]
    public string ClaimValue { get; set; } = string.Empty;
}
