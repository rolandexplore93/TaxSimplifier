using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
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
    public string Secret { get; set; }
    public string QrCodeUri { get; set; }
    public byte[] QrCodeImage { get; set; }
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
    private readonly IAuditService _auditService;

    public Enable2FACommandHandler(
        ITwoFactorService twoFactorService,
        IUserIdentityService userIdentityService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _twoFactorService = twoFactorService;
        _userIdentityService = userIdentityService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<Enable2FAResult> Handle(Enable2FACommand request, CancellationToken cancellationToken)
    {
        var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
        if (user == null)
        {
            throw new DomainException(
                userMessage: "Unable to enable 2FA. User account not found",
                logMessage: $"2FA enable attempted for non-existent user: {request.UserId}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: 404);
        }

        var secret = _twoFactorService.GenerateSecret();
        var qrCodeUri = _twoFactorService.GenerateQrCodeUri(user.Email, secret);
        var qrCodeImage = _twoFactorService.GenerateQrCodeImage(qrCodeUri);

        if (!string.IsNullOrEmpty(request.VerificationCode))
        {
            if (!_twoFactorService.ValidateTwoFactorCode(secret, request.VerificationCode))
            {
                throw new DomainException(
                    userMessage: "Invalid verification code. Please try again",
                    logMessage: $"Invalid 2FA verification code for user {request.UserId}",
                    errorCode: ErrorCodes.Auth2FAInvalidCode);
            }

            await _twoFactorService.EnableTwoFactorAsync(request.UserId, secret);
            _logger.LogInfo("2FA enabled for user {UserId}", request.UserId);

            await _auditService.LogWithPayloadAsync(
                AuditActionTags.TWO_FA_ENABLED,
                userId: request.UserId,
                userEmail: user.Email,
                ipAddress: null,
                requestPayload: new { UserId = request.UserId },
                severity: AuditSeverity.Information);

            return new Enable2FAResult
            {
                Secret = secret,
                QrCodeUri = qrCodeUri,
                QrCodeImage = qrCodeImage,
                RequiresVerification = false
            };
        }

        _logger.LogInfo("2FA setup initiated for user {UserId}", request.UserId);
        return new Enable2FAResult
        {
            Secret = secret,
            QrCodeUri = qrCodeUri,
            QrCodeImage = qrCodeImage,
            RequiresVerification = true
        };
    }
}
