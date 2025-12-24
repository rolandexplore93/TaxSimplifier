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
/// Command to logout user and revoke refresh token
/// This class now serves as BOTH the DTO and Command
/// </summary>
public class LogoutCommand : IRequest<bool>
{
    [Required]
    public string RefreshToken { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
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
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public LogoutCommandHandler(ITokenService tokenService, ILoggerManager loggerManager, IAuditService auditService)
    {
        _tokenService = tokenService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<bool> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = await _tokenService.RevokeTokenAsync(request.RefreshToken, request.IpAddress, "User logout");
            _loggerManager.LogInfo("User logged out successfully from IP: {IpAddress}", request.IpAddress);
            await _auditService.LogAsync(
                    AuditActionTags.USER_LOGOUT,
                    userId,
                    null,
                    null, // userRole
                    request.IpAddress,
                    null, // userAgent
                    null, // taxProfileId
                    null, // requestObject
                    AuditSeverity.Information
                );
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            _loggerManager.LogWarning("Logout attempted with invalid token from IP: {IpAddress}", request.IpAddress);
            return false;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during logout from IP: {IpAddress}", ex, request.IpAddress);
            return false;
        }
    }
}
