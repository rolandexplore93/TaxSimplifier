using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IEmailProvider _provider;
    private readonly IEmailTemplateService _templateService;
    private readonly EmailSettings _emailSettings;
    private readonly AppSettings _appSettings;
    private readonly ILoggerManager _logger;

    public EmailService(
        IEmailProvider provider,
        IEmailTemplateService templateService,
        IOptions<EmailSettings> emailSettings,
        IOptions<AppSettings> appSettings,
        ILoggerManager logger)
    {
        _provider = provider;
        _templateService = templateService;
        _emailSettings = emailSettings.Value;
        _appSettings = appSettings.Value;
        _logger = logger;
    }

    public async Task<bool> SendEmailConfirmationAsync(string toEmail, string firstName, string formattedUserId, string token)
    {
        var confirmationUrl = $"{_appSettings.BaseFrontendUrl}/auth/confirm-email?altToks={Uri.EscapeDataString(formattedUserId)}&token={Uri.EscapeDataString(token)}";
        var replacements = new Dictionary<string, string>
        {
            { "LogoUrl", _emailSettings.Templates.LogoUrl },
            { "BaseImageUrl", _emailSettings.Templates.BaseImageUrl },
            { "FirstName", firstName },
            { "ConfirmationUrl", confirmationUrl }
        };
        var htmlContent = await _templateService.RenderTemplateAsync("ConfirmEmail", replacements);
        return await SendEmailAsync(toEmail, _emailSettings.Templates.EmailConfirmationSubject, htmlContent);
    }

    public async Task<bool> SendPasswordResetAsync(string toEmail, string firstName, string token)
    {
        var resetUrl = $"{_appSettings.BaseFrontendUrl}/auth/reset-password?email={Uri.EscapeDataString(toEmail)}&token={Uri.EscapeDataString(token)}";
        var replacements = new Dictionary<string, string>
        {
            { "LogoUrl", _emailSettings.Templates.LogoUrl },
            { "BaseImageUrl", _emailSettings.Templates.BaseImageUrl },
            { "FirstName", firstName },
            { "ResetUrl", resetUrl }
        };
        var htmlContent = await _templateService.RenderTemplateAsync("PasswordReset", replacements);
        return await SendEmailAsync(toEmail, _emailSettings.Templates.PasswordResetSubject, htmlContent);
    }

    public async Task<bool> SendPasswordResetConfirmationAsync(string toEmail, string firstName)
    {
        var replacements = new Dictionary<string, string>
        {
            { "LogoUrl", _emailSettings.Templates.LogoUrl },
            { "BaseImageUrl", _emailSettings.Templates.BaseImageUrl },
            { "FirstName", firstName }
        };
        var htmlContent = await _templateService.RenderTemplateAsync("PasswordResetConfirmation", replacements);
        return await SendEmailAsync(toEmail, _emailSettings.Templates.PasswordResetConfirmationSubject, htmlContent);
    }

    public async Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName)
    {
        var replacements = new Dictionary<string, string>
        {
            { "LogoUrl", _emailSettings.Templates.LogoUrl },
            { "BaseImageUrl", _emailSettings.Templates.BaseImageUrl },
            { "FirstName", firstName },
            { "DashboardUrl", $"{_appSettings.BaseFrontendUrl}/dashboard" }
        };
        var htmlContent = await _templateService.RenderTemplateAsync("WelcomeEmail", replacements);
        return await SendEmailAsync(toEmail, _emailSettings.Templates.WelcomeSubject, htmlContent);
    }

    public async Task<bool> SendTwoFactorCodeAsync(string toEmail, string firstName, string code)
    {
        var htmlContent = $@"
            <!DOCTYPE html>
            </html>
        ";
        return await SendEmailAsync(toEmail, _emailSettings.Templates.TwoFactorSubject, htmlContent);
    }

    public async Task<bool> SendTPCInviteEmailAsync(string toEmail, string clientName, string taxPractitionerName, string formattedClientId, string token)
    {
        var activationLink = $"{_appSettings.BaseFrontendUrl}/auth/confirm-email?altToks={Uri.EscapeDataString(formattedClientId)}&token={Uri.EscapeDataString(token)}";
        var replacements = new Dictionary<string, string>
        {
            { "LogoUrl", _emailSettings.Templates.LogoUrl },
            { "BaseImageUrl", _emailSettings.Templates.BaseImageUrl },
            { "ClientName", clientName },
            { "TaxPractitionerName", taxPractitionerName },
            { "ActivationLink", activationLink }
        };
        var htmlContent = await _templateService.RenderTemplateAsync("SendTPCInviteEmail", replacements);
        return await SendEmailAsync(toEmail, _emailSettings.Templates.TPCInviteSubject, htmlContent);
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlContent)
    {
        if (!_emailSettings.EnableEmailSending)
        {
            _logger.LogWarning("Email sending is disabled. Email to {Email} not sent: {Subject}", toEmail, subject);
            return false;
        }
        return await _provider.SendEmailAsync(toEmail, subject, htmlContent);
    }


}
