using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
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
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public LogoutCommandHandler(ITokenService tokenService, ICurrentUserService currentUserService, ILoggerManager loggerManager, IAuditService auditService)
    {
        _tokenService = tokenService;
        _currentUserService = currentUserService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<bool> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var ipAddress = userContext?.IpAddress;

        try
        {
            var userId = await _tokenService.RevokeTokenAsync(request.RefreshToken, ipAddress, "User logout");
            _loggerManager.LogInfo("User logged out successfully from IP: {IpAddress}", ipAddress);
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
            _loggerManager.LogWarning("Logout attempted with invalid token from IP: {IpAddress}", ipAddress);
            return false;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during logout from IP: {IpAddress}", ex, ipAddress);
            return false;
        }
    }
}
