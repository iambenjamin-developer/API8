namespace API8.Services;

/// <summary>
/// Interfaz para el servicio de envío de correos electrónicos
/// </summary>
public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string subject, string body);
    Task SendEmailConfirmationAsync(string email, string userName, string confirmationLink);
    Task SendPasswordResetAsync(string email, string userName, string resetLink);
    Task SendWelcomeEmailAsync(string email, string userName);
}