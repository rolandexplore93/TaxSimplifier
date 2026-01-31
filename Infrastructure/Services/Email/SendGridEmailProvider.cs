using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace Infrastructure.Services.Email;

public class SendGridEmailProvider : IEmailProvider
{
    private readonly SendGridClient _sendGridClient;
    private readonly EmailSettings _emailSettings;
    private readonly ILoggerManager _logger;

    public SendGridEmailProvider(
        IOptions<EmailSettings> emailSettings,
        ILoggerManager logger)
    {
        _emailSettings = emailSettings.Value;
        _logger = logger;

        if (string.IsNullOrEmpty(_emailSettings.SendGridApiKey))
        {
            throw new ArgumentNullException(nameof(_emailSettings.SendGridApiKey), "SendGrid API key is required");
        }

        _sendGridClient = new SendGridClient(_emailSettings.SendGridApiKey);
    }

    public async Task<bool> SendEmailAsync(
        string toEmail,
        string subject,
        string htmlContent)
    {
        try
        {
            var from = new EmailAddress(_emailSettings.FromEmail, _emailSettings.FromName);
            var to = new EmailAddress(toEmail);

            var msg = MailHelper.CreateSingleEmail(
                from,
                to,
                subject,
                StripHtml(htmlContent),
                htmlContent);

            var response = await _sendGridClient.SendEmailAsync(msg);
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInfo("Email sent successfully via SendGrid to {Email}: {Subject}", toEmail, subject);
                return true;
            }

            var responseBody = await response.Body.ReadAsStringAsync();
            _logger.LogWarning("Failed to send email via SendGrid to {Email}. Status: {Status}, Response: {Response}", toEmail, response.StatusCode, responseBody);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error sending email via SendGrid to {Email}", ex, toEmail);
            return false;
        }
    }

    private string StripHtml(string html)
    {
        return System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", string.Empty);
    }
}
