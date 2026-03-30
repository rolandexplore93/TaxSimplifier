using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Behaviors;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

/// <summary>
/// Command to reset password
/// This class now serves as BOTH the DTO and Command (eliminating ResetPasswordRequest duplication)
/// </summary>
public class ResetPasswordCommand : IRequest<Unit>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }

    [Required]
    public string Token { get; set; }

    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [MaxLength(100)]
    public string NewPassword { get; set; }

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; }
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255)
            .Matches(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$")
            .WithMessage("Email contains invalid characters");

        RuleFor(x => x.Token)
           .NotEmpty();

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Passwords do not match");
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, Unit>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public ResetPasswordCommandHandler(
        IUserIdentityService userIdentityService,
        ICurrentUserService currentUserService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _currentUserService = currentUserService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        _loggerManager.LogInfo("Password reset attempt for email: {Email}", request.Email);

        await _userIdentityService.ResetUserPasswordAsync(request.Email, request.Token, request.NewPassword);

        _loggerManager.LogInfo("Password reset successful for email: {Email}", request.Email);

        await _auditService.LogAsync(
            Domain.Enums.AuditActionTags.PASSWORD_RESET_SUCCESS,
            null,
            request.Email,
            null,
            userContext?.IpAddress,
            null,
            null,
            null,
            Domain.Entities.AuditSeverity.Information
        );

        return Unit.Value;
    }
}
