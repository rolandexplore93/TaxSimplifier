using Application.Common.Logging;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to login a user
/// This class now serves as BOTH the DTO and Command (eliminating LoginRequest duplication)
/// </summary>
public class LoginCommand : IRequest<LoginResult>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }

    [Required]
    //[JsonIgnore]
    public string Password { get; set; }

    [JsonIgnore]
    public string IpAddress { get; set; }
}

public class LoginResult
{
    public bool Success { get; set; }
    public Guid UserId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string? FromPath { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = new List<string>();
    public bool RequiresTwoFactor { get; set; }
    public bool IsLockedOut { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public DateTime RefreshTokenExpiration { get; set; }
}

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Password)
            .NotEmpty();
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ITokenService _tokenService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public LoginCommandHandler(
        IUserIdentityService userIdentityService,
        ITokenService tokenService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _tokenService = tokenService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Login attempt for email: {Email} from IP: {IpAddress}",
            request.Email, request.IpAddress);

        try
        {
            var loginResult = await _userIdentityService.LoginAsync(request.Email, request.Password, request.IpAddress);

            if (!loginResult.Succeeded)
            {
                _loggerManager.LogWarning("Login failed for {Email}: {Errors}",
                    request.Email, string.Join(", ", loginResult.Errors));

                await _auditService.LogAsync(
                    AuditActionTags.USER_LOGIN_FAILED,
                    null,
                    request.Email,
                    null, // userRole
                    request.IpAddress,
                    null, // userAgent
                    null, // taxProfileId
                    null, // requestObject
                    AuditSeverity.Information
                );

                return new LoginResult
                {
                    Success = false,
                    RequiresTwoFactor = loginResult.RequiresTwoFactor,
                    IsLockedOut = loginResult.IsLockedOut,
                    Errors = loginResult.Errors
                };
            }

            // Generate JWT tokens
            var accessToken = _tokenService.GenerateAccessToken(
                loginResult.UserId,
                loginResult.Email,
                loginResult.Roles);

            var refreshToken = await _tokenService.CreateRefreshTokenAsync(
                loginResult.UserId,
                request.IpAddress);

            _loggerManager.LogInfo("User logged in successfully: {Email}", request.Email);

            await _auditService.LogAsync(
                    AuditActionTags.USER_LOGIN_SUCCESS,
                    loginResult.UserId,
                    request.Email,
                    loginResult.Roles.ToList(), // userRole
                    request.IpAddress,
                    null, // userAgent
                    null, // taxProfileId
                    null, // requestObject
                    AuditSeverity.Information
                );

            return new LoginResult
            {
                Success = true,
                UserId = loginResult.UserId,
                FirstName = loginResult.FirstName,
                LastName = loginResult.LastName,
                Email = loginResult.Email,
                FromPath = loginResult.FromPath,
                Roles = loginResult.Roles.ToList(),
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                AccessTokenExpiration = DateTime.UtcNow.AddMinutes(15),
                RefreshTokenExpiration = DateTime.UtcNow.AddDays(7)
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during login for {Email}", ex, request.Email);

            await _auditService.LogAsync(
                    AuditActionTags.USER_LOGIN_FAILED,
                    null,
                    request.Email,
                    null, // userRole
                    request.IpAddress,
                    null, // userAgent
                    null, // taxProfileId
                    null, // requestObject
                    AuditSeverity.Information
                );

            return new LoginResult
            {
                Success = false,
                Errors = new[] { "An error occurred during login. Please try again later." }
            };
        }
    }
}
