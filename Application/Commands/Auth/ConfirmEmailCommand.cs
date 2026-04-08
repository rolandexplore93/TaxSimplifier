using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Authorization.Behaviors;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

public class ConfirmEmailCommand : IRequest<ConfirmEmailResult>
{
    [Required]
    public string AltToks { get; set; }

    [JsonIgnore]
    public string UnformattedUserId => AltToks;

    [Required]
    public string Token { get; set; }
}

public class ConfirmEmailResult
{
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
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;
    private readonly JwtSettings _jwtSettings;

    public ConfirmEmailCommandHandler(
        IUserIdentityService userIdentityService,
        IReferralService referralService,
        ITokenService tokenService,
        ICurrentUserService currentUserService,
        ILoggerManager loggerManager,
        IAuditService auditService,
        IOptions<JwtSettings> jwtSettings)
    {
        _userIdentityService = userIdentityService;
        _referralService = referralService;
        _tokenService = tokenService;
        _currentUserService = currentUserService;
        _loggerManager = loggerManager;
        _auditService = auditService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<ConfirmEmailResult> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var ipAddress = userContext?.IpAddress;

        _loggerManager.LogInfo("Email confirmation attempt");
        var userDto = await _userIdentityService.ConfirmUserEmailAsync(request.UnformattedUserId, request.Token);

        // Generate authentication tokens for auto-login
        var accessToken = _tokenService.GenerateAccessToken(userDto.UserId, userDto.Email, userDto.Roles, ipAddress);
        var refreshToken = await _tokenService.CreateRefreshTokenAsync(userDto.UserId, ipAddress ?? "unknown");

        // Generate referral code for the user
        try
        {
            var referralCode = await _referralService.GenerateReferralCodeAsync(userDto.UserId);
            _loggerManager.LogInfo("Generated referral code {Code} for new user {UserId}", referralCode.Code, userDto.UserId);
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to generate referral code after email confirmation", ex);
            // Don't fail confirmation if referral code generation fails
        }

        // Credit activation bonus if user was referred
        try
        {
            if (userDto.ReferredBy.HasValue && !string.IsNullOrEmpty(userDto.ReferralCode))
            {
                await _referralService.CreditActivationBonusToReferrerAsync(
                    userDto.ReferredBy.Value,
                    userDto.UserId,
                    userDto.ReferralCode);
            }
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to credit activation bonus", ex);
        }

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.EMAIL_CONFIRMED,
            userDto.UserId,
            userDto.Email,
            userDto.Roles.ToList(),
            ipAddress,
            null,
            null,
            null,
            AuditSeverity.Information
        );

        return new ConfirmEmailResult
        {
            UserId = userDto.UserId,
            FirstName = userDto.FirstName,
            LastName = userDto.LastName,
            Email = userDto.Email,
            FromPath = userDto.FromPath,
            Roles = userDto.Roles,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiration = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            RefreshTokenExpiration = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays)
        };
    }
}
