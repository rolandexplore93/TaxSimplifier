using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;

namespace Application.Commands.Auth;

public class ConfirmEmailCommand : IRequest<bool>
{
    public string UserId { get; set; }
    public string Token { get; set; }
}

public class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Token)
            .NotEmpty();
    }
}

public class ConfirmEmailCommandHandler : IRequestHandler<ConfirmEmailCommand, bool>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public ConfirmEmailCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<bool> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Email confirmation attempt for user: {UserId}", request.UserId);

        try
        {
            var result = await _userIdentityService.ConfirmEmailAsync(request.UserId, request.Token);

            if (result)
            {
                _loggerManager.LogInfo("Email confirmed successfully for user: {UserId}", request.UserId);
            }
            else
            {
                _loggerManager.LogWarning("Email confirmation failed for user: {UserId}", request.UserId);
            }

            return result;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during email confirmation for user {UserId}", ex, request.UserId);
            return false;
        }
    }
}
