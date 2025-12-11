using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;

namespace Application.Commands.Auth;

public class ResendEmailConfirmationCommand : IRequest<bool>
{
    public string Email { get; set; }
}

public class ResendEmailConfirmationCommandValidator : AbstractValidator<ResendEmailConfirmationCommand>
{
    public ResendEmailConfirmationCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();
    }
}

public class ResendEmailConfirmationCommandHandler : IRequestHandler<ResendEmailConfirmationCommand, bool>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public ResendEmailConfirmationCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<bool> Handle(ResendEmailConfirmationCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Resend email confirmation requested for: {Email}", request.Email);

        try
        {
            var result = await _userIdentityService.ResendEmailConfirmationAsync(request.Email);

            if (result)
            {
                _loggerManager.LogInfo("Confirmation email resent successfully to: {Email}", request.Email);
            }
            else
            {
                _loggerManager.LogWarning("Resend confirmation email failed for: {Email}", request.Email);
            }

            // Always return true for security (don't reveal if email exists or is already confirmed)
            return true;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during resend email confirmation for {Email}", ex, request.Email);
            return false;
        }
    }
}
