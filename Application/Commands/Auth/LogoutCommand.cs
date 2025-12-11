using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;

namespace Application.Commands.Auth;

public class LogoutCommand : IRequest<bool>
{
    public string RefreshToken { get; set; }
    public string IpAddress { get; set; }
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

    public LogoutCommandHandler(ITokenService tokenService, ILoggerManager loggerManager)
    {
        _tokenService = tokenService;
        _loggerManager = loggerManager;
    }

    public async Task<bool> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _tokenService.RevokeTokenAsync(request.RefreshToken, request.IpAddress, "User logout");
            _loggerManager.LogInfo("User logged out successfully from IP: {IpAddress}", request.IpAddress);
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
