using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly IEmailProvider _provider;
    private readonly EmailSettings _emailSettings;
    private readonly ILoggerManager _logger;

    public EmailService(
        IEmailProvider provider,
        IOptions<EmailSettings> emailSettings,
        ILoggerManager logger)
    {
        _provider = provider;
        _emailSettings = emailSettings.Value;
        _logger = logger;
    }

    public async Task<bool> SendEmailConfirmationAsync(string toEmail, string firstName, string encryptedUserId, string token)
    {
        var confirmationUrl = $"{_emailSettings.BaseFrontendUrl}/auth/confirm-email?altToks={Uri.EscapeDataString(encryptedUserId)}&token={Uri.EscapeDataString(token)}";

        var htmlContent = $@"
        <!DOCTYPE html>
        <html lang=""en"">
          <head>
            <meta charset=""UTF-8"">
            <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
            <title>Confirm Your Email</title>
            <style>
              body {{
              margin: 0;
              padding: 0;
              font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
              background-color: #F8F9FA;
              }}
              .email-container {{
              max-width: 600px;
              margin: 40px auto;
              background-color: #FFFFFF;
              border-radius: 12px;
              overflow: hidden;
              box-shadow: 0 4px 12px rgba(45, 95, 63, 0.1);
              }}
              .header {{
              background: linear-gradient(135deg, #2D5F3F 0%, #4A7C59 100%);
              padding: 40px 20px;
              text-align: center;
              }}
              .logo {{
              font-size: 32px;
              font-weight: bold;
              color: #FFFFFF;
              margin: 0;
              letter-spacing: -0.5px;
              }}
              .logo-icon {{
              display: inline-block;
              width: 40px;
              height: 40px;
              background-color: #FFFFFF;
              border-radius: 8px;
              margin-right: 12px;
              vertical-align: middle;
              position: relative;
              }}
              .logo-icon::before {{
              content: '✓';
              position: absolute;
              top: 50%;
              left: 50%;
              transform: translate(-50%, -50%);
              color: #2D5F3F;
              font-size: 24px;
              font-weight: bold;
              }}
              .content {{
              padding: 40px 30px;
              }}
              .greeting {{
              font-size: 24px;
              font-weight: 600;
              color: #2C3E50;
              margin: 0 0 16px 0;
              }}
              .message {{
              font-size: 16px;
              line-height: 1.6;
              color: #5A6C7D;
              margin: 0 0 32px 0;
              }}
              .cta-button {{
              display: inline-block;
              background: linear-gradient(135deg, #2D5F3F 0%, #4A7C59 100%);
              color: #FFFFFF;
              text-decoration: none;
              padding: 16px 32px;
              border-radius: 8px;
              font-weight: 600;
              font-size: 16px;
              text-align: center;
              box-shadow: 0 4px 12px rgba(45, 95, 63, 0.2);
              transition: transform 0.2s;
              }}
              .cta-button:hover {{
              transform: translateY(-2px);
              box-shadow: 0 6px 16px rgba(45, 95, 63, 0.3);
              }}
              .divider {{
              margin: 32px 0;
              border: 0;
              border-top: 1px solid #E5E7EB;
              }}
              .alternative-link {{
              font-size: 14px;
              color: #5A6C7D;
              margin: 24px 0;
              }}
              .link-text {{
              word-break: break-all;
              color: #2D5F3F;
              text-decoration: none;
              font-size: 12px;
              }}
              .info-box {{
              background-color: #F8F9FA;
              border-left: 4px solid #E67E22;
              padding: 16px;
              margin: 24px 0;
              border-radius: 4px;
              }}
              .info-box p {{
              margin: 0;
              font-size: 14px;
              color: #5A6C7D;
              }}
              .footer {{
              background-color: #F8F9FA;
              padding: 24px 30px;
              text-align: center;
              font-size: 14px;
              color: #9CA3AF;
              }}
              .footer-links {{
              margin: 12px 0;
              }}
              .footer-link {{
              color: #2D5F3F;
              text-decoration: none;
              margin: 0 12px;
              }}
              @media only screen and (max-width: 600px) {{
              .email-container {{
              margin: 20px;
              border-radius: 8px;
              }}
              .content {{
              padding: 24px 20px;
              }}
              .greeting {{
              font-size: 20px;
              }}
              .cta-button {{
              display: block;
              width: 100%;
              }}
              }}
            </style>
          </head>
          <body>
            <div class=""email-container"">
              <div class=""header"">
                <h1 class=""logo"">
                  <span class=""logo-icon""></span>
                  FileMyTax
                </h1>
              </div>
              <div class=""content"">
                <h2 class=""greeting"">Welcome, {firstName}! 👋</h2>
                <p class=""message"">
                  Thank you for choosing FileMyTax to simplify your tax filing journey. We're excited to have you on board!
                </p>
                <p class=""message"">
                  To get started and activate your account, please confirm your email address by clicking the button below:
                </p>
                <div style=""text-align: center; margin: 32px 0;"">
                <a href=""{confirmationUrl}"" class=""cta-button"">Confirm Email Address</a>
              </div>
              <div class=""info-box"">
                <p><strong>⏱️ This link expires in 24 hours</strong></p>
              </div>
              <hr class=""divider"">
              <p class=""alternative-link"">
                <strong>Can't click the button?</strong><br>
                Copy and paste this link into your browser:
              </p>
              <p class=""link-text"">{confirmationUrl}</p>
              <hr class=""divider"">
              <p class=""message"" style=""font-size: 14px; color: #9CA3AF; margin-top: 24px;"">
              If you didn't create an account with FileMyTax, you can safely ignore this email.
              </p>
            </div>
            <div class=""footer"">
              <p style=""margin: 0 0 12px 0; font-weight: 600; color: #5A6C7D;"">FileMyTax</p>
              <p style=""margin: 0 0 12px 0;"">Simplifying taxes, one file at a time</p>
              <div class=""footer-links"">
                <a href=""#"" class=""footer-link"">Help Center</a>
                <a href=""#"" class=""footer-link"">Privacy Policy</a>
                <a href=""#"" class=""footer-link"">Terms</a>
              </div>
              <p style=""margin: 16px 0 0 0; font-size: 12px;"">&copy; 2025 FileMyTax. All rights reserved.</p>
            </div>
            </div>
          </body>
        </html>
        ";

        var plainTextContent = $@"
        Welcome to FileMyTax, {firstName}!

        Thank you for choosing FileMyTax to simplify your tax filing journey.

        Please confirm your email address by visiting: {confirmationUrl}

        This link will expire in 24 hours.

        If you didn't create an account, please ignore this email.

        ---
        © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.EmailConfirmationSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendPasswordResetAsync(string toEmail, string firstName, string token)
    {
        var resetUrl = $"{_emailSettings.BaseFrontendUrl}/auth/reset-password?email={Uri.EscapeDataString(toEmail)}&token={Uri.EscapeDataString(token)}";

        var htmlContent = $@"
            <!DOCTYPE html>
            <html lang=""en"">
              <head>
                <meta charset=""UTF-8"">
                <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
                <title>Reset Your Password</title>
                <style>
                  body {{
                  margin: 0;
                  padding: 0;
                  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
                  background-color: #F8F9FA;
                  }}
                  .email-container {{
                  max-width: 600px;
                  margin: 40px auto;
                  background-color: #FFFFFF;
                  border-radius: 12px;
                  overflow: hidden;
                  box-shadow: 0 4px 12px rgba(45, 95, 63, 0.1);
                  }}
                  .header {{
                  background: linear-gradient(135deg, #2D5F3F 0%, #4A7C59 100%);
                  padding: 40px 20px;
                  text-align: center;
                  }}
                  .logo {{
                  font-size: 32px;
                  font-weight: bold;
                  color: #FFFFFF;
                  margin: 0;
                  }}
                  .logo-icon {{
                  display: inline-block;
                  width: 40px;
                  height: 40px;
                  background-color: #FFFFFF;
                  border-radius: 8px;
                  margin-right: 12px;
                  vertical-align: middle;
                  position: relative;
                  }}
                  .logo-icon::before {{
                  content: '✓';
                  position: absolute;
                  top: 50%;
                  left: 50%;
                  transform: translate(-50%, -50%);
                  color: #2D5F3F;
                  font-size: 24px;
                  font-weight: bold;
                  }}
                  .content {{
                  padding: 40px 30px;
                  }}
                  .alert-icon {{
                  font-size: 48px;
                  text-align: center;
                  margin-bottom: 20px;
                  }}
                  .greeting {{
                  font-size: 24px;
                  font-weight: 600;
                  color: #2C3E50;
                  margin: 0 0 16px 0;
                  }}
                  .message {{
                  font-size: 16px;
                  line-height: 1.6;
                  color: #5A6C7D;
                  margin: 0 0 24px 0;
                  }}
                  .cta-button {{
                  display: inline-block;
                  background: linear-gradient(135deg, #2D5F3F 0%, #4A7C59 100%);
                  color: #FFFFFF;
                  text-decoration: none;
                  padding: 16px 32px;
                  border-radius: 8px;
                  font-weight: 600;
                  font-size: 16px;
                  box-shadow: 0 4px 12px rgba(45, 95, 63, 0.2);
                  }}
                  .warning-box {{
                  background-color: #FFF4E6;
                  border-left: 4px solid #E67E22;
                  padding: 20px;
                  margin: 24px 0;
                  border-radius: 4px;
                  }}
                  .warning-box strong {{
                  color: #E67E22;
                  display: block;
                  margin-bottom: 12px;
                  font-size: 16px;
                  }}
                  .warning-box ul {{
                  margin: 0;
                  padding-left: 20px;
                  color: #5A6C7D;
                  }}
                  .warning-box li {{
                  margin: 8px 0;
                  }}
                  .divider {{
                  margin: 32px 0;
                  border: 0;
                  border-top: 1px solid #E5E7EB;
                  }}
                  .link-text {{
                  word-break: break-all;
                  color: #2D5F3F;
                  font-size: 12px;
                  }}
                  .footer {{
                  background-color: #F8F9FA;
                  padding: 24px 30px;
                  text-align: center;
                  font-size: 14px;
                  color: #9CA3AF;
                  }}
                  @media only screen and (max-width: 600px) {{
                  .email-container {{
                  margin: 20px;
                  }}
                  .content {{
                  padding: 24px 20px;
                  }}
                  .cta-button {{
                  display: block;
                  width: 100%;
                  }}
                  }}
                </style>
              </head>
              <body>
                <div class=""email-container"">
                  <div class=""header"">
                    <h1 class=""logo"">
                      <span class=""logo-icon""></span>
                      FileMyTax
                    </h1>
                  </div>
                  <div class=""content"">
                    <div class=""alert-icon"">🔐</div>
                    <h2 class=""greeting"">Password Reset Request</h2>
                    <p class=""message"">
                      Hello {firstName},
                    </p>
                    <p class=""message"">
                      We received a request to reset your password. If you made this request, click the button below to create a new password:
                    </p>
                    <div style=""text-align: center; margin: 32px 0;"">
                    <a href=""{resetUrl}"" class=""cta-button"">Reset Password</a>
                  </div></br>
                  <div class=""warning-box"">
                    <strong>Security Notice</strong>
                    <ul>
                      <li>This link will expire in <strong>1 hour</strong></li>
                      <li>If you didn't request this reset, please ignore this email</li>
                      <li>Your password will not change until you create a new one</li>
                      <li>Never share this link with anyone</li>
                    </ul>
                  </div>
                  <hr class=""divider"">
                  <p class=""message"" style=""font-size: 14px;"">
                  <strong>Can't click the button?</strong><br>
                  Copy and paste this link into your browser:
                  </p>
                  <p class=""link-text"">{resetUrl}</p>
                  <hr class=""divider"">
                  <p class=""message"" style=""font-size: 14px; color: #9CA3AF;"">
                  If you didn't request a password reset, please contact our support team immediately to secure your account.
                  </p>
                </div>
                <div class=""footer"">
                  <p style=""margin: 0 0 12px 0; font-weight: 600; color: #5A6C7D;"">FileMyTax Security Team</p>
                  <p style=""margin: 16px 0 0 0; font-size: 12px;"">&copy; 2025 FileMyTax. All rights reserved.</p>
                </div>
                </div>
              </body>
            </html>
        ";

        var plainTextContent = $@"
        Password Reset Request

        Hello {firstName},

        We received a request to reset your account password.

        Reset your password by visiting: {resetUrl}

        SECURITY NOTICE:
        - This link expires in 1 hour
        - If you didn't request this, ignore this email
        - Your password won't change until you create a new one
        - Never share this link with anyone

        If you didn't request this reset, contact support immediately.

        ---
        FileMyTax Security Team
        © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.PasswordResetSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName)
    {
        var htmlContent = $@"
            <!DOCTYPE html>
            <html lang=""en"">
              <head>
                <meta charset=""UTF-8"">
                <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
                <title>Welcome to FileMyTax</title>
                <style>
                  body {{
                  margin: 0;
                  padding: 0;
                  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
                  background-color: #F8F9FA;
                  }}
                  .email-container {{
                  max-width: 600px;
                  margin: 40px auto;
                  background-color: #FFFFFF;
                  border-radius: 12px;
                  overflow: hidden;
                  box-shadow: 0 4px 12px rgba(45, 95, 63, 0.1);
                  }}
                  .header {{
                  background: linear-gradient(135deg, #2D5F3F 0%, #4A7C59 100%);
                  padding: 50px 20px;
                  text-align: center;
                  position: relative;
                  }}
                  .confetti {{
                  position: absolute;
                  top: 10px;
                  right: 10px;
                  font-size: 24px;
                  }}
                  .logo {{
                  font-size: 32px;
                  font-weight: bold;
                  color: #FFFFFF;
                  margin: 0;
                  }}
                  .logo-icon {{
                  display: inline-block;
                  width: 40px;
                  height: 40px;
                  background-color: #FFFFFF;
                  border-radius: 8px;
                  margin-right: 12px;
                  vertical-align: middle;
                  position: relative;
                  }}
                  .logo-icon::before {{
                  content: '✓';
                  position: absolute;
                  top: 50%;
                  left: 50%;
                  transform: translate(-50%, -50%);
                  color: #2D5F3F;
                  font-size: 24px;
                  font-weight: bold;
                  }}
                  .content {{
                  padding: 40px 30px;
                  }}
                  .celebration {{
                  font-size: 48px;
                  text-align: center;
                  margin-bottom: 20px;
                  }}
                  .greeting {{
                  font-size: 28px;
                  font-weight: 600;
                  color: #2C3E50;
                  margin: 0 0 16px 0;
                  text-align: center;
                  }}
                  .message {{
                  font-size: 16px;
                  line-height: 1.6;
                  color: #5A6C7D;
                  margin: 0 0 24px 0;
                  }}
                  .feature-grid {{
                  display: grid;
                  grid-template-columns: 1fr 1fr;
                  gap: 16px;
                  margin: 32px 0;
                  }}
                  .feature-card {{
                  background: linear-gradient(135deg, #F8F9FA 0%, #FFFFFF 100%);
                  border: 2px solid #E5E7EB;
                  border-radius: 8px;
                  padding: 20px;
                  text-align: center;
                  transition: transform 0.2s;
                  }}
                  .feature-card:hover {{
                  transform: translateY(-4px);
                  border-color: #2D5F3F;
                  }}
                  .feature-icon {{
                  font-size: 32px;
                  margin-bottom: 12px;
                  }}
                  .feature-title {{
                  font-size: 16px;
                  font-weight: 600;
                  color: #2D5F3F;
                  margin: 0 0 8px 0;
                  }}
                  .feature-description {{
                  font-size: 14px;
                  color: #5A6C7D;
                  margin: 0;
                  }}
                  .cta-button {{
                  display: inline-block;
                  background: linear-gradient(135deg, #2D5F3F 0%, #4A7C59 100%);
                  color: #FFFFFF;
                  text-decoration: none;
                  padding: 16px 32px;
                  border-radius: 8px;
                  font-weight: 600;
                  font-size: 16px;
                  box-shadow: 0 4px 12px rgba(45, 95, 63, 0.2);
                  }}
                  .highlight-box {{
                  background: linear-gradient(135deg, #F0FDF4 0%, #E8F5E9 100%);
                  border-left: 4px solid #2D5F3F;
                  padding: 20px;
                  margin: 24px 0;
                  border-radius: 4px;
                  }}
                  .footer {{
                  background-color: #F8F9FA;
                  padding: 24px 30px;
                  text-align: center;
                  font-size: 14px;
                  color: #9CA3AF;
                  }}
                  @media only screen and (max-width: 600px) {{
                  .feature-grid {{
                  grid-template-columns: 1fr;
                  }}
                  .email-container {{
                  margin: 20px;
                  }}
                  .content {{
                  padding: 24px 20px;
                  }}
                  }}
                </style>
              </head>
              <body>
                <div class=""email-container"">
                  <div class=""header"">
                    <h1 class=""logo"">
                      <span class=""logo-icon""></span>
                      FileMyTax
                    </h1>
                  </div>
                  <div class=""content"">
                    <h2 class=""greeting"">🎉 Welcome aboard, {firstName}!</h2>
                    <p class=""message"" style=""text-align: center; font-size: 18px; color: #2D5F3F; font-weight: 500;"">
                    Your email has been confirmed and your account is now active!
                    </p>
                    <div class=""highlight-box"">
                      <p style=""margin: 0; font-size: 14px; color: #5A6C7D;"">
                      Complete your profile and explore our features designed to simplify your tax filing processes.
                      </p>
                    </div>
                    <div class=""feature-grid"">
                      <div class=""feature-card"">
                        <h3 class=""feature-title"">📊 Tax Planning</h3>
                        <p class=""feature-description"">Start your bookkeeping by documenting your income and expenses every week.</p>
                      </div>
                      <div class=""feature-card"">
                        <h3 class=""feature-title"">💬 Expert Help</h3>
                        <p class=""feature-description"">Connect with professionals</p>
                      </div>
                    </div>
                    <div style=""text-align: center; margin: 32px 0;"">
                    <a href=""{_emailSettings.BaseFrontendUrl}/dashboard"" class=""cta-button"">Go to Dashboard</a>
                  </div>
                  <p class=""message"" style=""text-align: center; font-size: 14px; color: #9CA3AF; margin-top: 32px;"">
                  Need help getting started? Our support team is here for you 24/7.
                  </p>
                </div>
                <div class=""footer"">
                  <p style=""margin: 0 0 12px 0; font-weight: 600; color: #5A6C7D;"">FileMyTax</p>
                  <p style=""margin: 16px 0 0 0; font-size: 12px;"">&copy; 2025 FileMyTax. All rights reserved.</p>
                </div>
                </div>
              </body>
            </html>
        ";

        var plainTextContent = $@"
        🎉 Welcome to FileMyTax!

        Hello {firstName}!

        Your email has been confirmed and your account is now active!

        WHAT'S NEXT?
        ✓ Complete your profile
        ✓ Explore tax planning tools

        Get started: {_emailSettings.BaseFrontendUrl}/dashboard

        Need help? Our support team is here 24/7.

        ---
        FileMyTax - Simplifying taxes, one file at a time
        © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.WelcomeSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendTwoFactorCodeAsync(string toEmail, string firstName, string code)
    {
        var htmlContent = $@"
            <!DOCTYPE html>
            <html lang=""en"">
              <head>
                <meta charset=""UTF-8"">
                <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
                <title>Your Security Code</title>
                <style>
                  body {{
                  margin: 0;
                  padding: 0;
                  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif;
                  background-color: #F8F9FA;
                  }}
                  .email-container {{
                  max-width: 600px;
                  margin: 40px auto;
                  background-color: #FFFFFF;
                  border-radius: 12px;
                  overflow: hidden;
                  box-shadow: 0 4px 12px rgba(45, 95, 63, 0.1);
                  }}
                  .header {{
                  background: linear-gradient(135deg, #2D5F3F 0%, #4A7C59 100%);
                  padding: 40px 20px;
                  text-align: center;
                  }}
                  .logo {{
                  font-size: 32px;
                  font-weight: bold;
                  color: #FFFFFF;
                  margin: 0;
                  }}
                  .logo-icon {{
                  display: inline-block;
                  width: 40px;
                  height: 40px;
                  background-color: #FFFFFF;
                  border-radius: 8px;
                  margin-right: 12px;
                  vertical-align: middle;
                  position: relative;
                  }}
                  .logo-icon::before {{
                  content: '✓';
                  position: absolute;
                  top: 50%;
                  left: 50%;
                  transform: translate(-50%, -50%);
                  color: #2D5F3F;
                  font-size: 24px;
                  font-weight: bold;
                  }}
                  .content {{
                  padding: 40px 30px;
                  text-align: center;
                  }}
                  .security-icon {{
                  font-size: 64px;
                  margin-bottom: 20px;
                  }}
                  .greeting {{
                  font-size: 24px;
                  font-weight: 600;
                  color: #2C3E50;
                  margin: 0 0 16px 0;
                  }}
                  .message {{
                  font-size: 16px;
                  line-height: 1.6;
                  color: #5A6C7D;
                  margin: 0 0 32px 0;
                  }}
                  .code-container {{
                  background: linear-gradient(135deg, #F0FDF4 0%, #E8F5E9 100%);
                  border: 3px solid #2D5F3F;
                  border-radius: 12px;
                  padding: 32px;
                  margin: 32px auto;
                  max-width: 400px;
                  }}
                  .code {{
                  font-size: 48px;
                  font-weight: bold;
                  color: #2D5F3F;
                  letter-spacing: 12px;
                  font-family: 'Courier New', monospace;
                  margin: 0;
                  user-select: all;
                  }}
                  .code-label {{
                  font-size: 14px;
                  color: #5A6C7D;
                  margin-bottom: 16px;
                  font-weight: 600;
                  text-transform: uppercase;
                  letter-spacing: 1px;
                  }}
                  .timer-box {{
                  background-color: #FFF4E6;
                  border-left: 4px solid #E67E22;
                  padding: 16px;
                  margin: 24px 0;
                  border-radius: 4px;
                  }}
                  .timer-box p {{
                  margin: 0;
                  font-size: 16px;
                  color: #E67E22;
                  font-weight: 600;
                  }}
                  .security-tips {{
                  background-color: #F8F9FA;
                  border-radius: 8px;
                  padding: 20px;
                  margin: 32px 0;
                  text-align: left;
                  }}
                  .security-tips h3 {{
                  font-size: 16px;
                  color: #2D5F3F;
                  margin: 0 0 12px 0;
                  }}
                  .security-tips ul {{
                  margin: 0;
                  padding-left: 20px;
                  color: #5A6C7D;
                  }}
                  .security-tips li {{
                  margin: 8px 0;
                  font-size: 14px;
                  }}
                  .footer {{
                  background-color: #F8F9FA;
                  padding: 24px 30px;
                  text-align: center;
                  font-size: 14px;
                  color: #9CA3AF;
                  }}
                  @media only screen and (max-width: 600px) {{
                  .email-container {{
                  margin: 20px;
                  }}
                  .content {{
                  padding: 24px 20px;
                  }}
                  .code {{
                  font-size: 36px;
                  letter-spacing: 8px;
                  }}
                  .code-container {{
                  padding: 24px;
                  }}
                  }}
                </style>
              </head>
              <body>
                <div class=""email-container"">
                  <div class=""header"">
                    <h1 class=""logo"">
                      <span class=""logo-icon""></span>
                      FileMyTax
                    </h1>
                  </div>
                  <div class=""content"">
                    <h2 class=""greeting"">
                    Two-Factor Authentication 🔐</h2
                    <p class=""message"">
                      Hello {firstName},
                    </p>
                    <p class=""message"">
                      Here's your security code to complete your login:
                    </p>
                    <div class=""code-container"">
                      <div class=""code-label"">Your Security Code</div>
                      <p class=""code"">{code}</p>
                    </div>
                    <div class=""timer-box"">
                      <p>This code expires in 5 minutes</p>
                    </div>
                    <div class=""security-tips"">
                      <h3> Security Tips</h3>
                      <ul>
                        <li>Never share this code with anyone, including our support representatives</li>
                        <li>We will never ask for your code via email or phone</li>
                        <li>If you didn't request this code, secure your account immediately</li>
                        <li>Make sure you're on the official FileMyTax website</li>
                      </ul>
                    </div>
                    <p class=""message"" style=""font-size: 14px; color: #9CA3AF; margin-top: 32px;"">
                    If you didn't request this code, please contact our security team immediately.
                    </p>
                  </div>
                  <div class=""footer"">
                    <p style=""margin: 0 0 12px 0; font-weight: 600; color: #5A6C7D;"">FileMyTax Security Team</p>
                    <p style=""margin: 0 0 12px 0;"">Protecting your account 24/7</p>
                    <p style=""margin: 16px 0 0 0; font-size: 12px;"">&copy; 2025 FileMyTax. All rights reserved.</p>
                  </div>
                </div>
              </body>
            </html>
        ";

        var plainTextContent = $@"
        Two-Factor Authentication Code

        Hello {firstName},

        Your FileMyTax security code is: {code}

        This code expires in 5 minutes

        SECURITY TIPS:
        ✗ Never share this code with anyone
        ✗ We'll never ask for your code
        ✓ Contact us if you didn't request this
        ✓ Verify you're on the official FileMyTax site

        ---
        FileMyTax Security Team
        © 2025 FileMyTax. All rights reserved.";

        return await SendEmailAsync(toEmail, _emailSettings.Templates.TwoFactorSubject, htmlContent, plainTextContent);
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlContent, string? plainTextContent = null)
    {
        if (!_emailSettings.EnableEmailSending)
        {
            _logger.LogWarning("Email sending is disabled. Email to {Email} not sent: {Subject}", toEmail, subject);
            return true; // Return true in dev to not block functionality
        }

        return await _provider.SendEmailAsync(toEmail, null, subject, htmlContent, plainTextContent);
    }
}
