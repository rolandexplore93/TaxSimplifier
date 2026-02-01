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

    /// <summary>
    /// Resend API Key
    /// Can also be set via environment variable: RESEND_API_KEY
    /// </summary>
    public string? ResendApiKey { get; set; }
    public string FromEmail { get; set; }
    public string FromName { get; set; }
    public string BaseUrl { get; set; }
    public string BaseFrontendUrl { get; set; }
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
    public string LogoUrl { get; set; } = "https://filemytax-staging.vercel.app/images/logo_plain_new.png"; // Staging -https://filemytax-staging.vercel.app/images/logo_plain_new.png
    //public string LogoUrl { get; set; } = "https://filemytax-staging.vercel.app/images/logo_plain_new.png"; // Production -https://filemytax-staging.vercel.app/images/logo_plain_new.png
}

/// <summary>
/// Supported email providers
/// </summary>
public enum EmailProvider
{
    SendGrid = 1,
    Resend = 2
}
