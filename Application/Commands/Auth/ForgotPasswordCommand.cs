using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;

namespace Application.Commands.Auth;

public class ForgotPasswordCommand : IRequest<bool>
{
    public string Email { get; set; }
}

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
         .NotEmpty()
            .EmailAddress();
    }
}

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, bool>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public ForgotPasswordCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<bool> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Password reset requested for email: {Email}", request.Email);

        try
        {
            var result = await _userIdentityService.ForgotPasswordAsync(request.Email);

            if (result)
            {
                _loggerManager.LogInfo("Password reset email sent successfully to: {Email}", request.Email);
            }
            else
            {
                _loggerManager.LogWarning("Password reset requested for non-existent email: {Email}", request.Email);
            }

            // Always return true for security (don't reveal if email exists)
            return true;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during password reset request for {Email}", ex, request.Email);
            return false;
        }
    }
}
