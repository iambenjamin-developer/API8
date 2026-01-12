using API8.Models;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace API8.Services;

/// <summary>
/// Servicio para el envío de correos electrónicos
/// </summary>
public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IOptions<EmailSettings> emailSettings,
        ILogger<EmailService> logger)
    {
        _emailSettings = emailSettings.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
        try
        {
            using var client = new SmtpClient(_emailSettings.SmtpServer, _emailSettings.SmtpPort)
            {
                EnableSsl = _emailSettings.EnableSsl,
                Credentials = new NetworkCredential(_emailSettings.Username, _emailSettings.Password)
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(_emailSettings.SenderEmail, _emailSettings.SenderName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };

            mailMessage.To.Add(toEmail);

            await client.SendMailAsync(mailMessage);

            _logger.LogInformation("Email enviado exitosamente a {Email}", toEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar email a {Email}", toEmail);
            throw;
        }
    }

    public async Task SendEmailConfirmationAsync(string email, string userName, string confirmationLink)
    {
        var subject = "Confirma tu cuenta - BenjAPI";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <h2>¡Hola {userName}!</h2>
                <p>Gracias por registrarte en BenjAPI.</p>
                <p>Por favor, confirma tu cuenta haciendo clic en el siguiente enlace:</p>
                <p>
                    <a href='{confirmationLink}' 
                       style='background-color: #4CAF50; color: white; padding: 10px 20px; 
                              text-decoration: none; border-radius: 5px; display: inline-block;'>
                        Confirmar Email
                    </a>
                </p>
                <p>Si no creaste esta cuenta, puedes ignorar este correo.</p>
                <br/>
                <p>Saludos,<br/>El equipo de BenjAPI</p>
            </body>
            </html>";

        await SendEmailAsync(email, subject, body);
    }

    public async Task SendPasswordResetAsync(string email, string userName, string resetLink)
    {
        var subject = "Restablece tu contraseña - BenjAPI";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <h2>¡Hola {userName}!</h2>
                <p>Recibimos una solicitud para restablecer tu contraseña.</p>
                <p>Haz clic en el siguiente enlace para crear una nueva contraseña:</p>
                <p>
                    <a href='{resetLink}' 
                       style='background-color: #2196F3; color: white; padding: 10px 20px; 
                              text-decoration: none; border-radius: 5px; display: inline-block;'>
                        Restablecer Contraseña
                    </a>
                </p>
                <p>Este enlace expirará en 24 horas.</p>
                <p>Si no solicitaste restablecer tu contraseña, puedes ignorar este correo.</p>
                <br/>
                <p>Saludos,<br/>El equipo de BenjAPI</p>
            </body>
            </html>";

        await SendEmailAsync(email, subject, body);
    }

    public async Task SendWelcomeEmailAsync(string email, string userName)
    {
        var subject = "¡Bienvenido a BenjAPI!";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <h2>¡Bienvenido {userName}!</h2>
                <p>Tu cuenta ha sido confirmada exitosamente.</p>
                <p>Ya puedes comenzar a usar todos los servicios de BenjAPI.</p>
                <br/>
                <p>Saludos,<br/>El equipo de BenjAPI</p>
            </body>
            </html>";

        await SendEmailAsync(email, subject, body);
    }
}
