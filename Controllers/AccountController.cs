using API8.DTOs;
using API8.Models;
using API8.Services;
using BenjAPI.DTOs;
using BenjAPI.Models;
using BenjAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace API8.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IIdentityService _identityService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IIdentityService identityService,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _identityService = identityService;
        _logger = logger;
    }

    /// <summary>
    /// Registra un nuevo usuario en el sistema
    /// </summary>
    /// <param name="request">Datos de registro del usuario</param>
    /// <returns>Información del usuario creado</returns>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var (succeeded, userId, errors) = await _identityService.CreateUserAsync(
            request.UserName,
            request.Email,
            request.Password);

        if (!succeeded)
        {
            return BadRequest(new { errors });
        }

        // Actualizar propiedades adicionales si se proporcionaron
        if (!string.IsNullOrEmpty(request.FirstName) || !string.IsNullOrEmpty(request.LastName))
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                user.FirstName = request.FirstName;
                user.LastName = request.LastName;
                await _userManager.UpdateAsync(user);
            }
        }

        _logger.LogInformation("Usuario {UserId} registrado exitosamente", userId);

        return Ok(new
        {
            userId,
            userName = request.UserName,
            email = request.Email,
            message = "Usuario registrado exitosamente"
        });
    }

    /// <summary>
    /// Inicia sesión de un usuario
    /// </summary>
    /// <param name="request">Credenciales de inicio de sesión</param>
    /// <returns>Información del usuario autenticado</returns>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user == null)
        {
            return Unauthorized(new { message = "Credenciales inválidas" });
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            return Unauthorized(new { message = "Credenciales inválidas" });
        }

        _logger.LogInformation("Usuario {Email} inició sesión", request.Email);

        return Ok(new UserResponse
        {
            UserId = user.Id,
            UserName = user.UserName!,
            Email = user.Email!,
            FirstName = user.FirstName,
            LastName = user.LastName
        });
    }

    /// <summary>
    /// Cierra la sesión del usuario actual
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("Usuario cerró sesión");
        return Ok(new { message = "Sesión cerrada exitosamente" });
    }

    /// <summary>
    /// Obtiene la información del usuario autenticado actual
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        return Ok(new UserResponse
        {
            UserId = user.Id,
            UserName = user.UserName!,
            Email = user.Email!,
            FirstName = user.FirstName,
            LastName = user.LastName
        });
    }

    /// <summary>
    /// Elimina la cuenta del usuario actual
    /// </summary>
    [Authorize]
    [HttpDelete("delete")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteAccount()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var deleted = await _identityService.DeleteUserAsync(userId);

        if (!deleted)
        {
            return BadRequest(new { message = "No se pudo eliminar la cuenta" });
        }

        await _signInManager.SignOutAsync();

        return Ok(new { message = "Cuenta eliminada exitosamente" });
    }
}