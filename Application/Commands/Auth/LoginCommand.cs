using Application.Common.Logging;
using Application.Exceptions;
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

public class LoginCommand : IRequest<LoginResult>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }

    [Required]
    public string Password { get; set; }
}

public class LoginResult
{
   
    public Guid UserId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string? FromPath { get; set; }
    public IReadOnlyList<string> Roles { get; set; }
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
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "TaxPayer",  "TaxExpertLead", "TaxExpert",  "Sales", "CRO", "TaxPractitioner", "TaxPractitionerClient"
    };

    private readonly IUserIdentityService _userIdentityService;
    private readonly ITokenService _tokenService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;
    private readonly JwtSettings _jwtSettings;

    public LoginCommandHandler(
        IUserIdentityService userIdentityService,
        ITokenService tokenService,
        ICurrentUserService currentUserService,
        ILoggerManager loggerManager,
        IAuditService auditService,
        IOptions<JwtSettings> jwtSettings)
    {
        _userIdentityService = userIdentityService;
        _tokenService = tokenService;
        _currentUserService = currentUserService;
        _loggerManager = loggerManager;
        _auditService = auditService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var ipAddress = userContext?.IpAddress;

        _loggerManager.LogInfo("User {Email}: Login attempt from IP: {IpAddress}", request.Email, ipAddress);

        var userDto = await _userIdentityService.AuthenticateUserAsync(request.Email, request.Password, ipAddress);
        if (userDto == null)
        {
            await _auditService.LogWithPayloadAsync(
                AuditActionTags.USER_LOGIN_FAILED,
                null,
                request.Email,
                null,
                ipAddress,
                null,
                null,
                new { request.Email },
                AuditSeverity.Information
            );

            throw new DomainException(
                userMessage: "Invalid credentials",
                logMessage: $"User {request.Email}: Login failed: Invalid credentials",
                errorCode: ErrorCodes.AuthInvalidCredentials,
                statusCode: StatusCodes.Unauthorized);
        }

        var hasAllowedRole = userDto.Roles.Any(r => AllowedRoles.Contains(r));
        if (!hasAllowedRole)
        {
            _loggerManager.LogWarning("Login: access denied for {Email} with roles [{Roles}] - use internal-login instead", request.Email, string.Join(", ", userDto.Roles));

            await _auditService.LogWithPayloadAsync(
                AuditActionTags.USER_LOGIN_FAILED,
                userDto.UserId,
                request.Email,
                userDto.Roles.ToList(),
                ipAddress,
                null,
                null,
                new { request.Email, Reason = "InsufficientRole" },
                AuditSeverity.Warning
            );

            throw new DomainException(
                userMessage: "Login access denied. Contact support for guidance.",
                logMessage: $"Login: {request.Email} denied - roles [{string.Join(", ", userDto.Roles)}] not permitted on /login",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        var accessToken = _tokenService.GenerateAccessToken(userDto.UserId, userDto.Email, userDto.Roles, ipAddress);
        var refreshToken = await _tokenService.CreateRefreshTokenAsync(userDto.UserId, ipAddress);

        _loggerManager.LogInfo("User {Email}: login successful", request.Email);

        await _auditService.LogWithPayloadAsync(
                AuditActionTags.USER_LOGIN_SUCCESS,
                userDto.UserId,
                request.Email,
                userDto.Roles.ToList(),
                ipAddress,
                null,
                null,
                new { request.Email },
                AuditSeverity.Information
            );

        return new LoginResult
        {
            UserId = userDto.UserId,
            FirstName = userDto.FirstName,
            LastName = userDto.LastName,
            Email = userDto.Email,
            FromPath = userDto.FromPath,
            Roles = userDto.Roles.ToList(),
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiration = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            RefreshTokenExpiration = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays)
        };
    }
}
