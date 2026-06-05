namespace Application.Interfaces;

public interface IEmailService
{
    Task<bool> SendEmailConfirmationAsync(string toEmail, string firstName, string formattedUserId, string token);
    Task<bool> SendPasswordResetAsync(string toEmail, string firstName, string token);
    Task<bool> SendPasswordResetConfirmationAsync(string toEmail, string firstName);
    Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName);
    Task<bool> SendTwoFactorCodeAsync(string toEmail, string firstName, string code);
    Task<bool> SendEmailAsync(string toEmail, string subject, string htmlContent);
    Task<bool> SendTPCInviteEmailAsync(string toEmail, string clientName, string taxPractitionerName, string formattedClientId, string token);

}
