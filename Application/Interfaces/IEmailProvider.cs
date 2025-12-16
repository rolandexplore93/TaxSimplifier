namespace Application.Interfaces;

/// <summary>
/// Abstraction for email service providers (SendGrid, Resend)
/// </summary>
public interface IEmailProvider
{
    /// <summary>
    /// Sends an email using the configured provider
    /// </summary>
    /// <param name="toEmail">Recipient email address</param>
    /// <param name="toName">Recipient name (optional)</param>
    /// <param name="subject">Email subject</param>
    /// <param name="htmlContent">HTML body content</param>
    /// <param name="plainTextContent">Plain text fallback content</param>
    /// <returns>True if email sent successfully, false otherwise</returns>
    Task<bool> SendEmailAsync(
        string toEmail,
        string? toName,
        string subject,
        string htmlContent,
        string? plainTextContent = null);
}
