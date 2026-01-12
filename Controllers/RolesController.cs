using API8.Constants;
using API8.DTOs;
using API8.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API8.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
[ApiController]
[Route("api/[controller]")]
public class RolesController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ILogger<RolesController> _logger;

    public RolesController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ILogger<RolesController> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los roles del sistema
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    public IActionResult GetAllRoles()
    {
        var roles = _roleManager.Roles.Select(r => r.Name).ToList();
        return Ok(roles);
    }

    /// <summary>
    /// Asigna un rol a un usuario
    /// </summary>
    [HttpPost("assign")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AssignRole([FromBody] AssignRoleRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);

        if (user == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        if (!await _roleManager.RoleExistsAsync(request.Role))
        {
            return BadRequest(new { message = "Rol no existe" });
        }

        if (await _userManager.IsInRoleAsync(user, request.Role))
        {
            return BadRequest(new { message = "El usuario ya tiene este rol" });
        }

        var result = await _userManager.AddToRoleAsync(user, request.Role);

        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Error al asignar rol", errors = result.Errors });
        }

        _logger.LogInformation("Rol {Role} asignado al usuario {UserId}", request.Role, request.UserId);

        return Ok(new { message = $"Rol {request.Role} asignado exitosamente" });
    }

    /// <summary>
    /// Remueve un rol de un usuario
    /// </summary>
    [HttpPost("remove")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RemoveRole([FromBody] AssignRoleRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);

        if (user == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        if (!await _userManager.IsInRoleAsync(user, request.Role))
        {
            return BadRequest(new { message = "El usuario no tiene este rol" });
        }

        var result = await _userManager.RemoveFromRoleAsync(user, request.Role);

        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Error al remover rol", errors = result.Errors });
        }

        _logger.LogInformation("Rol {Role} removido del usuario {UserId}", request.Role, request.UserId);

        return Ok(new { message = $"Rol {request.Role} removido exitosamente" });
    }

    /// <summary>
    /// Obtiene los roles de un usuario
    /// </summary>
    [HttpGet("user/{userId}")]
    [ProducesResponseType(typeof(IList<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserRoles(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(roles);
    }

    /// <summary>
    /// Agrega un claim personalizado a un usuario
    /// </summary>
    [HttpPost("claims/add")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AddClaim([FromBody] AddClaimRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);

        if (user == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        var claim = new Claim(request.ClaimType, request.ClaimValue);
        var result = await _userManager.AddClaimAsync(user, claim);

        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Error al agregar claim", errors = result.Errors });
        }

        _logger.LogInformation("Claim {ClaimType} agregado al usuario {UserId}", request.ClaimType, request.UserId);

        return Ok(new { message = "Claim agregado exitosamente" });
    }

    /// <summary>
    /// Obtiene los claims de un usuario
    /// </summary>
    [HttpGet("claims/user/{userId}")]
    [ProducesResponseType(typeof(IDictionary<string, string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserClaims(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        var claims = await _userManager.GetClaimsAsync(user);
        var claimsDictionary = claims.ToDictionary(c => c.Type, c => c.Value);

        return Ok(claimsDictionary);
    }

    /// <summary>
    /// Remueve un claim de un usuario
    /// </summary>
    [HttpPost("claims/remove")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RemoveClaim([FromBody] AddClaimRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);

        if (user == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        var claim = new Claim(request.ClaimType, request.ClaimValue);
        var result = await _userManager.RemoveClaimAsync(user, claim);

        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Error al remover claim", errors = result.Errors });
        }

        _logger.LogInformation("Claim {ClaimType} removido del usuario {UserId}", request.ClaimType, request.UserId);

        return Ok(new { message = "Claim removido exitosamente" });
    }
}