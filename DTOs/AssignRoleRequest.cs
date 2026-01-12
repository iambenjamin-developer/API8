using System.ComponentModel.DataAnnotations;

namespace API8.DTOs;

public class AssignRoleRequest
{
    [Required(ErrorMessage = "El ID de usuario es requerido")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es requerido")]
    public string Role { get; set; } = string.Empty;
}
