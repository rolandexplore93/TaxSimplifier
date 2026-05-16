using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Behaviors;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Commands.Auth;

public class InternalLoginCommand : IRequest<LoginResult>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class InternalLoginCommandValidator : AbstractValidator<InternalLoginCommand>
{
    public InternalLoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("A valid email address is required");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required");
    }
}

public class InternalLoginCommandHandler : IRequestHandler<InternalLoginCommand, LoginResult>
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Admin", "Support", "Developer"
    };

    private readonly IUserIdentityService _userIdentityService;
    private readonly ITokenService _tokenService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;
    private readonly JwtSettings _jwtSettings;

    public InternalLoginCommandHandler(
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

    public async Task<LoginResult> Handle(InternalLoginCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var ipAddress = userContext?.IpAddress;

        _loggerManager.LogInfo("InternalLogin: attempt by {Email} from IP {IpAddress}", request.Email, ipAddress);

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
                new { request.Email, Source = "InternalLogin" },
                AuditSeverity.Warning
            );

            throw new DomainException(
                userMessage: "Invalid credentials",
                logMessage: $"InternalLogin: failed for {request.Email} - invalid credentials",
                errorCode: ErrorCodes.AuthInvalidCredentials,
                statusCode: StatusCodes.Unauthorized);
        }

        var hasAllowedRole = userDto.Roles.Any(r => AllowedRoles.Contains(r));
        if (!hasAllowedRole)
        {
            _loggerManager.LogWarning("InternalLogin: unauthorised attempt by {Email} with roles [{Roles}]", request.Email, string.Join(", ", userDto.Roles));

            await _auditService.LogWithPayloadAsync(
                AuditActionTags.USER_LOGIN_FAILED,
                userDto.UserId,
                request.Email,
                userDto.Roles.ToList(),
                ipAddress,
                null,
                null,
                new { request.Email, Source = "InternalLogin", Reason = "InsufficientRole" },
                AuditSeverity.Warning
            );

            throw new DomainException(
                userMessage: "Login access denied to restricted resource. Contact Support for guidance.",
                logMessage: $"InternalLogin: {request.Email} denied - roles [{string.Join(", ", userDto.Roles)}] not in allowed list",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        var accessToken = _tokenService.GenerateAccessToken(userDto.UserId, userDto.Email, userDto.Roles, ipAddress);
        var refreshToken = await _tokenService.CreateRefreshTokenAsync(userDto.UserId, ipAddress);

        _loggerManager.LogInfo("InternalLogin: success for {Email} with role(s) [{Roles}]", request.Email, string.Join(", ", userDto.Roles));

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.USER_LOGIN_SUCCESS,
            userDto.UserId,
            request.Email,
            userDto.Roles.ToList(),
            ipAddress,
            null,
            null,
            new { request.Email, Source = "InternalLogin" },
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
