using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ILoggerManager _logger;
    private readonly SendGridClient _sendGridClient;

    public EmailService(IOptions<EmailSettings> emailSettings, ILoggerManager logger)
    {
        _emailSettings = emailSettings.Value;
        _logger = logger;
        _sendGridClient = new SendGridClient(_emailSettings.SendGridApiKey);
    }

    public async Task<bool> SendEmailConfirmationAsync(string toEmail, string firstName, string userId, string token)
    {
        var confirmationUrl = $"{_emailSettings.BaseUrl}/auth/confirm-email?userId={userId}&token={Uri.EscapeDataString(token)}";
        var htmlContent = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                            .header {{ background-color: #4CAF50; color: white; padding: 20px; text-align: center; }}
                .content {{ padding: 20px; background-color: #f9f9f9; }}
                    .button {{ display: inline-block; padding: 12px 24px; background-color: #4CAF50; color: white; text-decoration: none; border-radius: 4px; margin: 20px 0; }}
                    .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
                </style>
            </head>
            <body>
                 <div class='container'>
                    <div class='header'>
                        <h1>FileMyTax</h1>
                    </div>
                    <div class='content'>
                        <h2>Welcome, {firstName}!</h2>
                        <p>Thank you for registering with FileMyTax. Please confirm your email address to activate your account.</p>
                        <p style='text-align: center;'>
                                <a href='{confirmationUrl}' class='button'>Confirm Email Address</a>
                        </p>
                        <p>Or copy and paste this link into your browser:</p>
                        <p style='word-break: break-all; font-size: 12px;'>{confirmationUrl}</p>
                        <p>This link will expire in 24 hours.</p>
                        <p>If you didn't create an account, please ignore this email.</p>
                    </div>
                    <div class='footer'>
                        <p>&copy; 2025 FileMyTax. All rights reserved.</p>
                    </div>
                 </div>
            </body>
            </html>";

        var plainTextContent = $@"
            Welcome to FileMyTax, {firstName}!
    
            Please confirm your email address by visiting: {confirmationUrl}
  
            This link will expire in 24 hours.
    
            If you didn't create an account, please ignore this email.
      
            © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.EmailConfirmationSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendPasswordResetAsync(string toEmail, string firstName, string token)
    {
        var resetUrl = $"{_emailSettings.BaseUrl}/auth/reset-password?email={Uri.EscapeDataString(toEmail)}&token={Uri.EscapeDataString(token)}";

        var htmlContent = $@"
        <!DOCTYPE html>
        <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background-color: #FF5722; color: white; padding: 20px; text-align: center; }}
                    .content {{ padding: 20px; background-color: #f9f9f9; }}
                    .button {{ display: inline-block; padding: 12px 24px; background-color: #FF5722; color: white; text-decoration: none; border-radius: 4px; margin: 20px 0; }}
                    .warning {{ background-color: #fff3cd; border-left: 4px solid #ffc107; padding: 10px; margin: 15px 0; }}
                    .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>Password Reset Request</h1>
                    </div>
                    <div class='content'>
                        <h2>Hello, {firstName}</h2>
                        <p>We received a request to reset your password for your FileMyTax account.</p>
                        <p style='text-align: center;'>
                            <a href='{resetUrl}' class='button'>Reset Password</a>
                        </p>
                        <p>Or copy and paste this link into your browser:</p>
                        <p style='word-break: break-all; font-size: 12px;'>{resetUrl}</p>
                        <div class='warning'>
                            <strong>Security Notice:</strong>
                            <ul>
                                <li>This link will expire in 1 hour</li>
                                <li>If you didn't request this reset, please ignore this email</li>
                                <li>Your password will not change until you create a new one</li>
                            </ul>
                        </div>
                    </div>
                    <div class='footer'>
                        <p>&copy; 2025 FileMyTax. All rights reserved.</p>
                    </div>
                </div>
            </body>
        </html>";

        var plainTextContent = $@"
            Password Reset Request.
            
            Hello {firstName},
            We received a request to reset your password for your FileMyTax account.
            Reset your password by visiting: {resetUrl}
            This link will expire in 1 hour.
            If you didn't request this reset, please ignore this email. Your password will not change.
            © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.PasswordResetSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName)
    {
        var htmlContent = $@"
        <!DOCTYPE html>
        <html>
        <head>
            <style>
                body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background-color: #2196F3; color: white; padding: 20px; text-align: center; }}
                .content {{ padding: 20px; background-color: #f9f9f9; }}
                .features {{ background-color: white; padding: 15px; margin: 15px 0; border-radius: 4px; }}
                .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h1>Welcome to FileMyTax!</h1>
                </div>
                <div class='content'>
                    <h2>Hello, {firstName}!</h2>
                    <p>Your email has been confirmed and your account is now active.</p>
                    <div class='features'>
                        <h3>What's Next?</h3>
                        <ul>
                            <li>Complete your profile</li>
                            <li>Enable two-factor authentication for added security</li>
                            <li>Explore our tax planning tools</li>
                            <li>Connect with tax experts</li>
                        </ul>
                    </div>
                    <p>If you have any questions, our support team is here to help!</p>
                </div>
                <div class='footer'>
                    <p>&copy; 2025 FileMyTax. All rights reserved.</p>
                </div>
            </div>
        </body>
        </html>";

        var plainTextContent = $@"
            Welcome to FileMyTax!
       
            Hello {firstName}!
            Your email has been confirmed and your account is now active.
      
            What's Next?
            - Complete your profile
            - Enable two-factor authentication for added security
            - Explore our tax planning tools
            - Connect with tax experts
            If you have any questions, our support team is here to help!
            © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.WelcomeSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendTwoFactorCodeAsync(string toEmail, string firstName, string code)
    {
        var htmlContent = $@"
        <!DOCTYPE html>
        <html>
        <head>
            <style>
                 body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                .header {{ background-color: #9C27B0; color: white; padding: 20px; text-align: center; }}
                .content {{ padding: 20px; background-color: #f9f9f9; }}
                .code {{ font-size: 32px; font-weight: bold; text-align: center; background-color: #fff; padding: 20px; margin: 20px 0; border: 2px dashed #9C27B0; letter-spacing: 8px; }}
                .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
            </style>
        </head>
        <body>
            <div class='container'>
                <div class='header'>
                    <h1>Two-Factor Authentication</h1>
                    </div>
                    <div class='content'>
                    <h2>Hello, {firstName}</h2>
                    <p>Your two-factor authentication code is:</p>
                    <div class='code'>{code}</div>
                    <p>This code will expire in 5 minutes.</p>
                    <p>If you didn't request this code, please secure your account immediately.</p>
                </div>
                <div class='footer'>
                    <p>&copy; 2025 FileMyTax. All rights reserved.</p>
                </div>
            </div>
        </body>
        </html>";

        var plainTextContent = $@"
            Two-Factor Authentication Code
            
            Hello {firstName},
            Your authentication code is: {code}
            This code will expire in 5 minutes.
            If you didn't request this code, please secure your account immediately.
            © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.TwoFactorSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlContent, string plainTextContent = null)
    {
        if (!_emailSettings.EnableEmailSending)
        {
            _logger.LogWarning("Email sending is disabled. Email to {Email} not sent: {Subject}", toEmail, subject);
            return true; // Return true in dev to not block functionality
        }

        try
        {
            var from = new EmailAddress(_emailSettings.FromEmail, _emailSettings.FromName);
            var to = new EmailAddress(toEmail);
            var msg = MailHelper.CreateSingleEmail(
            from,
            to,
            subject,
                  plainTextContent ?? StripHtml(htmlContent),
                      htmlContent);

            var response = await _sendGridClient.SendEmailAsync(msg);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInfo("Email sent successfully to {Email}: {Subject}", toEmail, subject);
                return true;
            }

            var responseBody = await response.Body.ReadAsStringAsync();
            _logger.LogWarning("Failed to send email to {Email}. Status: {Status}, Response: {Response}",
            toEmail, response.StatusCode, responseBody);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error sending email to {Email}", ex, toEmail);
            return false;
        }
    }

    private string StripHtml(string html)
    {
        return System.Text.RegularExpressions.Regex.Replace(html, "<.*?>", string.Empty);
    }
}
