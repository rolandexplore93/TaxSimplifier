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

namespace Application.Commands.Auth;

/// <summary>
/// Command to logout user and revoke refresh token
/// This class now serves as BOTH the DTO and Command
/// </summary>
public class LogoutCommand : IRequest<bool>
{
    [Required]
    public string RefreshToken { get; set; }
}

public class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty();
    }
}

public class LogoutCommandHandler : IRequestHandler<LogoutCommand, bool>
{
    private readonly ITokenService _tokenService;
    private readonly ITokenBlacklistService _tokenBlacklistService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;
    private readonly JwtSettings _jwtSettings;

    public LogoutCommandHandler(
        ITokenService tokenService,
        ITokenBlacklistService tokenBlacklistService,
        ICurrentUserService currentUserService,
        ILoggerManager loggerManager,
        IAuditService auditService,
        IOptions<JwtSettings> jwtSettings)
    {
        _tokenService = tokenService;
        _tokenBlacklistService = tokenBlacklistService;
        _currentUserService = currentUserService;
        _loggerManager = loggerManager;
        _auditService = auditService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<bool> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var ipAddress = userContext?.IpAddress;
        try
        {
            var userId = await _tokenService.RevokeTokenAsync(request.RefreshToken, ipAddress, "User logout");

            // Blacklist the current access token so it cannot be used even before expiry
            if (!string.IsNullOrEmpty(userContext?.AccessTokenJti))
            {
                _tokenBlacklistService.BlacklistToken(userContext.AccessTokenJti, TimeSpan.FromMinutes(_jwtSettings.AccessTokenExpirationMinutes));
            }

            _loggerManager.LogInfo("User {UserId}: Logged out from IP: {IpAddress}", userId, ipAddress);
            await _auditService.LogWithPayloadAsync(
                    AuditActionTags.USER_LOGOUT,
                    userId,
                    null,
                    null,
                    ipAddress,
                    null,
                    null,
                    null,
                    AuditSeverity.Information
                );
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            _loggerManager.LogWarning("User {UserId}: Logout attempted with invalid token from IP: {IpAddress}", userContext?.UserId, ipAddress);
            return false;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("User {UserId}: Error during logout from IP: {IpAddress}", ex, userContext?.UserId, ipAddress);
            return false;
        }
    }
}
