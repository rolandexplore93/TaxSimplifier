using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Behaviors;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to refresh access token
/// This class now serves as BOTH the DTO and Command (eliminating RefreshTokenRequest duplication)
/// </summary>
public class RefreshTokenCommand : IRequest<RefreshTokenResult>
{
    [Required]
    public string RefreshToken { get; set; }
}

public class RefreshTokenResult
{
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public DateTime RefreshTokenExpiration { get; set; }

}

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty();
    }
}

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, RefreshTokenResult>
{
    private readonly ITokenService _tokenService;
    private readonly IUserIdentityService _userIdentityService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenCommandHandler(
        ITokenService tokenService,
        IUserIdentityService userIdentityService,
        IRefreshTokenRepository refreshTokenRepository,
        ICurrentUserService currentUserService,
        ILoggerManager loggerManager,
        IOptions<JwtSettings> jwtSettings)
    {
        _tokenService = tokenService;
        _userIdentityService = userIdentityService;
        _refreshTokenRepository = refreshTokenRepository;
        _currentUserService = currentUserService;
        _loggerManager = loggerManager;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<RefreshTokenResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var ipAddress = userContext?.IpAddress;

        _loggerManager.LogInfo("Refresh token request from IP: {IpAddress}", ipAddress);

        // Validate refresh token
        var existingToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken);

        if (existingToken == null || !existingToken.IsActive)
        {
            throw new DomainException(
                userMessage: "Invalid or expired refresh token. Please login again",
                logMessage: $"Invalid refresh token attempt from IP: {ipAddress}",
                errorCode: ErrorCodes.AuthInvalidRefreshToken,
                statusCode: StatusCodes.Unauthorized);
        }

        // Get user details
        var userDetails = await _userIdentityService.GetUserByIdAsync(existingToken.UserId);
        if (userDetails == null)
        {
            throw new DomainException(
                userMessage: "Invalid or expired refresh token. Please login again",
                logMessage: $"Refresh token valid but user {existingToken.UserId} not found",
                errorCode: ErrorCodes.AuthInvalidRefreshToken,
                statusCode: StatusCodes.Unauthorized);
        }

        // Generate new tokens
        var accessToken = _tokenService.GenerateAccessToken(
            userDetails.UserId,
            userDetails.Email,
            userDetails.Roles,
            ipAddress);

        var newRefreshToken = await _tokenService.CreateRefreshTokenAsync(
             userDetails.UserId,
             ipAddress);

        // Revoke old token and create new one
        existingToken.RevokedAt = DateTime.UtcNow;
        existingToken.RevokedByIp = ipAddress;
        existingToken.ReplacedByToken = newRefreshToken;
        await _refreshTokenRepository.UpdateAsync(existingToken);

        _loggerManager.LogInfo("Tokens refreshed successfully for user: {Email}", userDetails.Email);

        return new RefreshTokenResult
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            AccessTokenExpiration = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            RefreshTokenExpiration = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays)
        };
    }
}
