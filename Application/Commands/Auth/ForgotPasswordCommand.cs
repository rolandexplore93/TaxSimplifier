using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Auth;

/// <summary>
/// Command to request password reset
/// This class now serves as BOTH the DTO and Command (eliminating ForgotPasswordRequest duplication)
/// </summary>
public class ForgotPasswordCommand : IRequest<bool>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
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
