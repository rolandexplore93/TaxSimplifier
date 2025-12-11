namespace Application.Settings;

public class EmailSettings
{
    public string SendGridApiKey { get; set; }
    public string FromEmail { get; set; }
    public string FromName { get; set; }
    public string BaseUrl { get; set; }
    public bool EnableEmailSending { get; set; } = true;
    public EmailTemplateSettings Templates { get; set; } = new();
}

public class EmailTemplateSettings
{
    public string EmailConfirmationSubject { get; set; } = "Confirm Your Email - FileMyTax";
    public string PasswordResetSubject { get; set; } = "Reset Your Password - FileMyTax";
    public string WelcomeSubject { get; set; } = "Welcome to FileMyTax";
    public string TwoFactorSubject { get; set; } = "Your Two-Factor Authentication Code";
}
