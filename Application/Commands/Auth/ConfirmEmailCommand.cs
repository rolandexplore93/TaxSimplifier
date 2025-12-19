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

    [JsonIgnore]
    public string EncryptedUserId => AltToks;

    [Required]
    public string Token { get; set; }

    //public string? FromPath { get; set; }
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

    // Authentication tokens for auto-login after email confirmation
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public DateTime RefreshTokenExpiration { get; set; }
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
    private readonly ITokenService _tokenService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public ConfirmEmailCommandHandler(
        IUserIdentityService userIdentityService,
        IReferralService referralService,
        ITokenService tokenService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _referralService = referralService;
        _tokenService = tokenService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<ConfirmEmailResult> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Email confirmation attempt");

        // URL decode the token (handles %2B, %2F, %3D encoding)
        var decodedToken = System.Web.HttpUtility.UrlDecode(request.Token);

        // Base64 decode token
        //var decodedToken = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(request.Token));


        var result = await _userIdentityService.ConfirmEmailAsync(request.EncryptedUserId, decodedToken);

        if (!result.Success)
        {
            return new ConfirmEmailResult
            {
                Success = false
            };
        }

        _loggerManager.LogInfo("Email confirmed successfully for user: {Email}", result.Email);

        // Generate authentication tokens for auto-login
        var accessToken = _tokenService.GenerateAccessToken(
            result.UserId,
            result.Email,
            result.Roles);

        var refreshToken = await _tokenService.CreateRefreshTokenAsync(
            result.UserId,
            "email-confirmation"); // IP address placeholder for email confirmation

        // Generate referral code for the user
        try
        {
            var referralCode = await _referralService.GenerateReferralCodeAsync(result.UserId);
            _loggerManager.LogInfo("Generated referral code {Code} for user {UserId}", referralCode.Code, result.UserId);
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to generate referral code after email confirmation", ex);
            // Don't fail confirmation if referral code generation fails
        }

        // Credit activation bonus if user was referred
        try
        {
            await _referralService.CreditActivationBonusAsync(result.UserId);
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to credit activation bonus", ex);
            // Don't fail confirmation if bonus crediting fails
        }

        await _auditService.LogAsync(
            AuditActionTags.EMAIL_CONFIRMED,
            result.UserId,
            result.Email,
            result.Roles.ToList(),
            null, // IP address
            null, // User agent
            null, // Tax profile ID
            JsonSerializer.Serialize(new { result.Email, result.FirstName, result.LastName }),
            AuditSeverity.Information
  );

        return new ConfirmEmailResult
        {
            Success = true,
            UserId = result.UserId,
            FirstName = result.FirstName,
            LastName = result.LastName,
            Email = result.Email,
            FromPath = result.FromPath,
            Roles = result.Roles,
            // NEW: Include tokens for auto-login
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiration = DateTime.UtcNow.AddMinutes(15),
            RefreshTokenExpiration = DateTime.UtcNow.AddDays(7)
        };
    }
}
