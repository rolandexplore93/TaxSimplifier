using Application.Common.Logging;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to confirm user email
/// This class now serves as BOTH the DTO and Command (eliminating ConfirmEmailRequest duplication)
/// </summary>
public class ConfirmEmailCommand : IRequest<ConfirmEmailResult>
{
    [Required]
    public string AltToks { get; set; }

    //[Required]
    [JsonIgnore]
    public string EncryptedUserId => AltToks;

    [Required]
    public string Token { get; set; }

    public string? FromPath { get; set; }
}

public class ConfirmEmailResult
{
    public bool Success { get; set; }
    public Guid UserId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string? FromPath { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = new List<string>();
}

public class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.AltToks)
            .NotEmpty()
            .WithMessage("AltToks is required");

        RuleFor(x => x.Token)
            .NotEmpty()
                .WithMessage("Confirmation token is required");
    }
}

public class ConfirmEmailCommandHandler : IRequestHandler<ConfirmEmailCommand, ConfirmEmailResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly IReferralService _referralService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public ConfirmEmailCommandHandler(
        IUserIdentityService userIdentityService,
        IReferralService referralService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _referralService = referralService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<ConfirmEmailResult> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Email confirmation attempt");

        var result = await _userIdentityService.ConfirmEmailAsync(request.EncryptedUserId, request.Token);

        if (result.Success)
        {
            _loggerManager.LogInfo("Email confirmed successfully for user: {Email}", result.Email);

            // Generate referral code for the user
            try
            {
                var userId = Guid.Parse(await ExtractUserIdFromEmailResultAsync(result.Email));
                var referralCode = await _referralService.GenerateReferralCodeAsync(userId);
                _loggerManager.LogInfo("Generated referral code {Code} for user {UserId}", referralCode.Code, userId);
            }
            catch (Exception ex)
            {
                _loggerManager.LogError("Failed to generate referral code after email confirmation", ex);
                // Don't fail confirmation if referral code generation fails
            }

            // Credit activation bonus if user was referred
            try
            {
                var userId = Guid.Parse(await ExtractUserIdFromEmailResultAsync(result.Email));
                await _referralService.CreditActivationBonusAsync(userId);
            }
            catch (Exception ex)
            {
                _loggerManager.LogError("Failed to credit activation bonus", ex);
                // Don't fail confirmation if bonus crediting fails
            }

            await _auditService.LogAsync(
                AuditActionTags.EMAIL_CONFIRMED,
                null, // UserId not easily available here
                result.Email,
                result.Roles.ToList(),
                null,
                null,
                null,
                JsonSerializer.Serialize(new { result.Email, result.FirstName, result.LastName }),
                AuditSeverity.Information
            );
        }

        return result;
    }

    private async Task<string> ExtractUserIdFromEmailResultAsync(string email)
    {
        var userDetails = await _userIdentityService.GetUserByEmailAsync(email);
        return userDetails.Id.ToString();
    }
}
