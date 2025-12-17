using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;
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
    public string IpAddress { get; set; }
}

public class RefreshTokenResult
{
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public DateTime RefreshTokenExpiration { get; set; }
    public bool Success { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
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

    public RefreshTokenCommandHandler(
        ITokenService tokenService,
        IUserIdentityService userIdentityService,
        IRefreshTokenRepository refreshTokenRepository,
        ILoggerManager loggerManager)
    {
        _tokenService = tokenService;
        _userIdentityService = userIdentityService;
        _refreshTokenRepository = refreshTokenRepository;
        _loggerManager = loggerManager;
    }

    public async Task<RefreshTokenResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Refresh token request from IP: {IpAddress}", request.IpAddress);

        try
        {
            // Validate refresh token
            var existingToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken);

            if (existingToken == null || !existingToken.IsActive)
            {
                _loggerManager.LogWarning("Invalid or expired refresh token from IP: {IpAddress}", request.IpAddress);
                return new RefreshTokenResult
                {
                    Success = false,
                    Errors = new[] { "Invalid or expired refresh token" }
                };
            }

            // Get user details
            var userDetails = await _userIdentityService.GetUserByIdAsync(existingToken.UserId);
            if (userDetails == null)
            {
                _loggerManager.LogWarning("User not found for refresh token. UserId: {UserId}", existingToken.UserId);
                return new RefreshTokenResult
                {
                    Success = false,
                    Errors = new[] { "User not found" }
                };
            }

            // Generate new tokens
            var accessToken = _tokenService.GenerateAccessToken(
                userDetails.Id,
                userDetails.Email,
                userDetails.Roles);

            // Revoke old token and create new one
            existingToken.RevokedAt = DateTime.UtcNow;
            existingToken.RevokedByIp = request.IpAddress;

            var newRefreshToken = await _tokenService.CreateRefreshTokenAsync(
                 userDetails.Id,
                 request.IpAddress);

            existingToken.ReplacedByToken = newRefreshToken;
            await _refreshTokenRepository.UpdateAsync(existingToken);

            _loggerManager.LogInfo("Tokens refreshed successfully for user: {Email}", userDetails.Email);

            return new RefreshTokenResult
            {
                AccessToken = accessToken,
                RefreshToken = newRefreshToken,
                AccessTokenExpiration = DateTime.UtcNow.AddMinutes(15),
                RefreshTokenExpiration = DateTime.UtcNow.AddDays(7),
                Success = true
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during token refresh from IP: {IpAddress}", ex, request.IpAddress);
            return new RefreshTokenResult
            {
                Success = false,
                Errors = new[] { "An error occurred during token refresh. Please try again later." }
            };
        }
    }
}
