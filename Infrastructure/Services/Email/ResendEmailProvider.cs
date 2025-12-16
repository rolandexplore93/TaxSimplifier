using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;
using Resend;

namespace Infrastructure.Services.Email;

/// <summary>
/// Email provider implementation using Resend
/// </summary>
public class ResendEmailProvider : IEmailProvider
{
    private readonly IResend _resend;
    private readonly EmailSettings _emailSettings;
    private readonly ILoggerManager _logger;

    public ResendEmailProvider(
        IResend resend,
        IOptions<EmailSettings> emailSettings,
        ILoggerManager logger)
    {
        _resend = resend;
        _emailSettings = emailSettings.Value;
        _logger = logger;
    }

    public async Task<bool> SendEmailAsync(
        string toEmail,
        string? toName,
        string subject,
        string htmlContent,
        string? plainTextContent = null)
    {
        try
        {
            var message = new EmailMessage();
            message.From = _emailSettings.FromEmail;
            message.To.Add(toEmail);
            message.Subject = subject;
            message.HtmlBody = htmlContent;

            if (!string.IsNullOrEmpty(plainTextContent))
            {
                message.TextBody = plainTextContent;
            }

            await _resend.EmailSendAsync(message);

            _logger.LogInfo("Email sent successfully via Resend to {Email}: {Subject}", toEmail, subject);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to send email via Resend to {Email}: {Subject}", ex, toEmail, subject);
            return false;
        }
    }
}
