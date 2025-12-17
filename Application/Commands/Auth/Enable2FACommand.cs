using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to enable two-factor authentication
/// This class now serves as BOTH the DTO and Command
/// </summary>
// User can only enable 2FA for themselves
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users, AllowOwnerAccess = true)]
public class Enable2FACommand : IRequest<Enable2FAResult>
{
    [JsonIgnore]
    public Guid UserId { get; set; }

    [StringLength(6, MinimumLength = 6)]
    public string? VerificationCode { get; set; } // Optional: for verification after setup
}

public class Enable2FAResult
{
    public bool Success { get; set; }
    public string Secret { get; set; }
    public string QrCodeUri { get; set; }
    public byte[] QrCodeImage { get; set; }
    public string Message { get; set; }
    public bool RequiresVerification { get; set; }
}

public class Enable2FACommandValidator : AbstractValidator<Enable2FACommand>
{
    public Enable2FACommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public class Enable2FACommandHandler : IRequestHandler<Enable2FACommand, Enable2FAResult>
{
    private readonly ITwoFactorService _twoFactorService;
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _logger;

    public Enable2FACommandHandler(
       ITwoFactorService twoFactorService,
    IUserIdentityService userIdentityService,
   ILoggerManager logger)
    {
        _twoFactorService = twoFactorService;
        _userIdentityService = userIdentityService;
        _logger = logger;
    }

    public async Task<Enable2FAResult> Handle(Enable2FACommand request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                return new Enable2FAResult
                {
                    Success = false,
                    Message = "User not found"
                };
            }

            // Generate new secret
            var secret = _twoFactorService.GenerateSecret();
            var qrCodeUri = _twoFactorService.GenerateQrCodeUri(user.Email, secret);
            var qrCodeImage = _twoFactorService.GenerateQrCodeImage(qrCodeUri);

            // If verification code provided, verify and enable
            if (!string.IsNullOrEmpty(request.VerificationCode))
            {
                if (!_twoFactorService.ValidateTwoFactorCode(secret, request.VerificationCode))
                {
                    return new Enable2FAResult
                    {
                        Success = false,
                        Message = "Invalid verification code"
                    };
                }

                await _twoFactorService.EnableTwoFactorAsync(request.UserId, secret);
                _logger.LogInfo("2FA enabled for user {UserId}", request.UserId);

                return new Enable2FAResult
                {
                    Success = true,
                    Secret = secret,
                    QrCodeUri = qrCodeUri,
                    QrCodeImage = qrCodeImage,
                    Message = "Two-factor authentication enabled successfully"
                };
            }

            // Return setup information for verification
            _logger.LogInfo("2FA setup initiated for user {UserId}", request.UserId);
            return new Enable2FAResult
            {
                Success = true,
                Secret = secret,
                QrCodeUri = qrCodeUri,
                QrCodeImage = qrCodeImage,
                Message = "Scan the QR code with your authenticator app and enter the code to verify",
                RequiresVerification = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error enabling 2FA for user {UserId}", ex, request.UserId);
            return new Enable2FAResult
            {
                Success = false,
                Message = "An error occurred while enabling 2FA"
            };
        }
    }
}
