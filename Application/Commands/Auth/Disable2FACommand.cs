using Application.Common.Logging;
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
/// Command to disable two-factor authentication
/// This class now serves as BOTH the DTO and Command
/// </summary>
// User can only disable 2FA for themselves
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users, AllowOwnerAccess = true)]
public class Disable2FACommand : IRequest<bool>
{
    [JsonIgnore]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "Code must be 6 digits")]
    public string Code { get; set; }
}

public class Disable2FACommandValidator : AbstractValidator<Disable2FACommand>
{
    public Disable2FACommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Length(6);
    }
}

public class Disable2FACommandHandler : IRequestHandler<Disable2FACommand, bool>
{
    private readonly ITwoFactorService _twoFactorService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public Disable2FACommandHandler(ITwoFactorService twoFactorService, ILoggerManager logger, IAuditService auditService)
    {
        _twoFactorService = twoFactorService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<bool> Handle(Disable2FACommand request, CancellationToken cancellationToken)
    {
        try
        {
            // Verify code before disabling
            var secret = await _twoFactorService.GetUserSecretAsync(request.UserId);
            if (string.IsNullOrEmpty(secret))
                return false;

            var isValid = _twoFactorService.ValidateTwoFactorCode(secret, request.Code);
            if (!isValid)
            {
                _logger.LogWarning("Invalid 2FA code when attempting to disable for user {UserId}", request.UserId);
                return false;
            }

            var result = await _twoFactorService.DisableTwoFactorAsync(request.UserId);
            if (result)
            {
                _logger.LogInfo("2FA disabled for user {UserId}", request.UserId);

                await _auditService.LogWithPayloadAsync(
                    AuditActionTags.TWO_FA_DISABLED,
                    userId: request.UserId,
                    ipAddress: null,
                    requestPayload: new { UserId = request.UserId },
                    severity: AuditSeverity.Warning);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error disabling 2FA for user {UserId}", ex, request.UserId);
            return false;
        }
    }
}
