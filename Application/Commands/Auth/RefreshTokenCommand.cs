using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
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

    [JsonIgnore]
    public string? IpAddress { get; set; }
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
    private readonly ILoggerManager _loggerManager;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenCommandHandler(
        ITokenService tokenService,
        IUserIdentityService userIdentityService,
        IRefreshTokenRepository refreshTokenRepository,
        ILoggerManager loggerManager,
        IOptions<JwtSettings> jwtSettings)
    {
        _tokenService = tokenService;
        _userIdentityService = userIdentityService;
        _refreshTokenRepository = refreshTokenRepository;
        _loggerManager = loggerManager;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<RefreshTokenResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Refresh token request from IP: {IpAddress}", request.IpAddress);

        // Validate refresh token
        var existingToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken);

        if (existingToken == null || !existingToken.IsActive)
        {
            throw new DomainException(
                userMessage: "Invalid or expired refresh token. Please login again",
                logMessage: $"Invalid refresh token attempt from IP: {request.IpAddress}",
                errorCode: ErrorCodes.AuthInvalidRefreshToken,
                statusCode: 401);
        }

        // Get user details
        var userDetails = await _userIdentityService.GetUserByIdAsync(existingToken.UserId);
        if (userDetails == null)
        {
            throw new DomainException(
                userMessage: "Invalid or expired refresh token. Please login again",
                logMessage: $"Refresh token valid but user {existingToken.UserId} not found",
                errorCode: ErrorCodes.AuthInvalidRefreshToken,
                statusCode: 401);
        }

        // Generate new tokens
        var accessToken = _tokenService.GenerateAccessToken(
            userDetails.UserId,
            userDetails.Email,
            userDetails.Roles);

        // Revoke old token and create new one
        existingToken.RevokedAt = DateTime.UtcNow;
        existingToken.RevokedByIp = request.IpAddress;

        var newRefreshToken = await _tokenService.CreateRefreshTokenAsync(
             userDetails.UserId,
             request.IpAddress);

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
