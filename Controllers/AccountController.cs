using API8.Constants;
using API8.DTOs;
using API8.Models;
using API8.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text;

namespace API8.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IIdentityService _identityService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEmailService _emailService;
    private readonly JwtSettings _jwtSettings;
    private readonly AppSettings _appSettings;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        IIdentityService identityService,
        IJwtTokenService jwtTokenService,
        IEmailService emailService,
        IOptions<JwtSettings> jwtSettings,
        IOptions<AppSettings> appSettings,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _identityService = identityService;
        _jwtTokenService = jwtTokenService;
        _emailService = emailService;
        _jwtSettings = jwtSettings.Value;
        _appSettings = appSettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Registra un nuevo usuario y envía email de confirmación
    /// </summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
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

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null)
        {
            // Actualizar propiedades adicionales
            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            await _userManager.UpdateAsync(user);

            // Asignar rol por defecto
            await _userManager.AddToRoleAsync(user, AppRoles.User);

            // Agregar claims personalizados iniciales
            await _userManager.AddClaimAsync(user, new Claim(AppClaims.CanViewReports, "true"));

            // Generar token de confirmación de email
            var emailToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(emailToken));

            var confirmationLink = $"{_appSettings.AppUrl}/api/account/confirm-email?userId={userId}&token={encodedToken}";

            // Enviar email de confirmación
            try
            {
                await _emailService.SendEmailConfirmationAsync(user.Email!, user.UserName!, confirmationLink);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al enviar email de confirmación");
                // No falla el registro si el email no se puede enviar
            }
        }

        _logger.LogInformation("Usuario {UserId} registrado exitosamente", userId);

        return Ok(new
        {
            userId,
            userName = request.UserName,
            email = request.Email,
            message = "Usuario registrado exitosamente. Por favor, confirma tu email."
        });
    }

    /// <summary>
    /// Confirma el email del usuario
    /// </summary>
    [AllowAnonymous]
    [HttpGet("confirm-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail([FromQuery] string userId, [FromQuery] string token)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token))
        {
            return BadRequest(new { message = "Usuario o token inválido" });
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return BadRequest(new { message = "Usuario no encontrado" });
        }

        var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Error al confirmar el email", errors = result.Errors });
        }

        // Enviar email de bienvenida
        try
        {
            await _emailService.SendWelcomeEmailAsync(user.Email!, user.UserName!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar email de bienvenida");
        }

        _logger.LogInformation("Email confirmado para usuario {UserId}", userId);

        return Ok(new { message = "Email confirmado exitosamente" });
    }

    /// <summary>
    /// Reenvía el email de confirmación
    /// </summary>
    [AllowAnonymous]
    [HttpPost("resend-confirmation-email")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResendConfirmationEmail([FromBody] ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            // Por seguridad, no revelar si el usuario existe
            return Ok(new { message = "Si el email existe, se enviará un correo de confirmación" });
        }

        if (user.EmailConfirmed)
        {
            return BadRequest(new { message = "El email ya está confirmado" });
        }

        var emailToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(emailToken));

        var confirmationLink = $"{_appSettings.AppUrl}/api/account/confirm-email?userId={user.Id}&token={encodedToken}";

        await _emailService.SendEmailConfirmationAsync(user.Email!, user.UserName!, confirmationLink);

        return Ok(new { message = "Email de confirmación reenviado" });
    }

    /// <summary>
    /// Inicia sesión y retorna tokens JWT
    /// </summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user == null || !user.IsActive)
        {
            return Unauthorized(new { message = "Credenciales inválidas" });
        }

        // Verificar si el email está confirmado (opcional, puedes deshabilitarlo)
        // if (!user.EmailConfirmed)
        // {
        //     return Unauthorized(new { message = "Por favor confirma tu email antes de iniciar sesión" });
        // }

        var isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Password);

        if (!isPasswordValid)
        {
            return Unauthorized(new { message = "Credenciales inválidas" });
        }

        // Obtener roles del usuario
        var roles = await _userManager.GetRolesAsync(user);

        // Generar tokens
        var accessToken = _jwtTokenService.GenerateAccessToken(
            user.Id,
            user.UserName!,
            user.Email!,
            roles);

        var refreshToken = _jwtTokenService.GenerateRefreshToken();

        // Guardar refresh token y última fecha de login
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationInDays);
        user.LastLoginDate = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("Usuario {Email} inició sesión exitosamente", request.Email);

        return Ok(new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = _jwtSettings.ExpirationInMinutes * 60,
            User = new UserResponse
            {
                UserId = user.Id,
                UserName = user.UserName!,
                Email = user.Email!,
                FirstName = user.FirstName,
                LastName = user.LastName
            }
        });
    }

    /// <summary>
    /// Solicita el restablecimiento de contraseña
    /// </summary>
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user == null)
        {
            // Por seguridad, no revelar si el usuario existe
            return Ok(new { message = "Si el email existe, se enviará un correo para restablecer la contraseña" });
        }

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(resetToken));

        var resetLink = $"{_appSettings.ClientUrl}/reset-password?email={user.Email}&token={encodedToken}";

        await _emailService.SendPasswordResetAsync(user.Email!, user.UserName!, resetLink);

        _logger.LogInformation("Email de restablecimiento de contraseña enviado a {Email}", request.Email);

        return Ok(new { message = "Si el email existe, se enviará un correo para restablecer la contraseña" });
    }

    /// <summary>
    /// Restablece la contraseña del usuario
    /// </summary>
    [AllowAnonymous]
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var user = await _userManager.FindByEmailAsync(request.Email);

        if (user == null)
        {
            return BadRequest(new { message = "Usuario no encontrado" });
        }

        var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
        var result = await _userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);

        if (!result.Succeeded)
        {
            return BadRequest(new { message = "Error al restablecer la contraseña", errors = result.Errors });
        }

        _logger.LogInformation("Contraseña restablecida para usuario {UserId}", user.Id);

        return Ok(new { message = "Contraseña restablecida exitosamente" });
    }

    /// <summary>
    /// Renueva el access token usando el refresh token
    /// </summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var principal = _jwtTokenService.GetPrincipalFromExpiredToken(request.AccessToken);

        if (principal == null)
        {
            return Unauthorized(new { message = "Token inválido" });
        }

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { message = "Token inválido" });
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null ||
            user.RefreshToken != request.RefreshToken ||
            user.RefreshTokenExpiryTime <= DateTime.UtcNow)
        {
            return Unauthorized(new { message = "Refresh token inválido o expirado" });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var newAccessToken = _jwtTokenService.GenerateAccessToken(
            user.Id,
            user.UserName!,
            user.Email!,
            roles);

        var newRefreshToken = _jwtTokenService.GenerateRefreshToken();

        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationInDays);
        await _userManager.UpdateAsync(user);

        _logger.LogInformation("Token renovado para usuario {UserId}", userId);

        return Ok(new LoginResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken,
            ExpiresIn = _jwtSettings.ExpirationInMinutes * 60,
            User = new UserResponse
            {
                UserId = user.Id,
                UserName = user.UserName!,
                Email = user.Email!,
                FirstName = user.FirstName,
                LastName = user.LastName
            }
        });
    }

    /// <summary>
    /// Cierra sesión (revoca refresh token)
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user != null)
        {
            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            await _userManager.UpdateAsync(user);
        }

        _logger.LogInformation("Usuario {UserId} cerró sesión", userId);

        return Ok(new { message = "Sesión cerrada exitosamente" });
    }

    /// <summary>
    /// Obtiene información del usuario actual
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserWithRolesResponse), StatusCodes.Status200OK)]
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

        var roles = await _userManager.GetRolesAsync(user);
        var claims = await _userManager.GetClaimsAsync(user);

        return Ok(new UserWithRolesResponse
        {
            UserId = user.Id,
            UserName = user.UserName!,
            Email = user.Email!,
            FirstName = user.FirstName,
            LastName = user.LastName,
            EmailConfirmed = user.EmailConfirmed,
            IsActive = user.IsActive,
            Roles = roles,
            Claims = claims.ToDictionary(c => c.Type, c => c.Value)
        });
    }

    /// <summary>
    /// Elimina la cuenta del usuario actual
    /// </summary>
    [Authorize]
    [HttpDelete("delete")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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

        return Ok(new { message = "Cuenta eliminada exitosamente" });
    }
}