using Application.Common.Logging;
using Application.Interfaces;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Auth;

/// <summary>
/// Command to resend email confirmation
/// This class now serves as BOTH the DTO and Command
/// </summary>
public class ResendEmailConfirmationCommand : IRequest<bool>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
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
            await _userIdentityService.SendEmailConfirmationAsync(request.Email);
            _loggerManager.LogInfo("Confirmation email resent successfully to: {Email}", request.Email);
            return true;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during resend email confirmation for {Email}", ex, request.Email);
            return false;
        }
    }
}
