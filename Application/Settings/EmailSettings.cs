namespace Application.Settings;

public class EmailSettings
{
    /// <summary>
    /// Email provider to use
    /// </summary>
    public EmailProvider Provider { get; set; } = EmailProvider.Resend;

    /// <summary>
    /// SendGrid API Key
    /// </summary>
    public string? SendGridApiKey { get; set; }

    public string FromEmail { get; set; }
    public string FromName { get; set; }
    public bool EnableEmailSending { get; set; } = true;
    public EmailTemplateSettings Templates { get; set; } = new();
}

public class EmailTemplateSettings
{
    public string EmailConfirmationSubject { get; set; } = "FileMyTax: Please Verify Your Email Address";
    public string WelcomeSubject { get; set; } = "Welcome to FileMyTax";
    public string PasswordResetSubject { get; set; } = "FileMyTax: Reset Your Password";
    public string PasswordResetConfirmationSubject { get; set; } = "FileMyTax: Your Account Password Has Been Changed";
    public string TwoFactorSubject { get; set; } = "FileMyTax: Your Two-Factor Authentication Code";
    public string TPCInviteSubject { get; set; } = "FileMyTax: You've Been Invited";
    public string LogoUrl { get; set; } = "https://filemytax-staging-2026.vercel.app/images/logo_plain_new.png"; // Staging -https://filemytax-staging-2026.vercel.app/images/logo_plain_new.png
    public string BaseImageUrl { get; set; } = "https://filemytax-staging-2026.vercel.app";
}

/// <summary>
/// Supported email providers
/// </summary>
public enum EmailProvider
{
    SendGrid = 1,
    Resend = 2
}
