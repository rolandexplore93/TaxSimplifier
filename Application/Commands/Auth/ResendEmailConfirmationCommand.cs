using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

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
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public ResendEmailConfirmationCommandHandler(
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

    public async Task<bool> Handle(ResendEmailConfirmationCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        _loggerManager.LogInfo("Resend email confirmation requested for: {Email}", request.Email);

        await _userIdentityService.SendEmailConfirmationAsync(request.Email);
        _loggerManager.LogInfo("Confirmation email resent successfully to: {Email}", request.Email);

        await _auditService.LogAsync(
            AuditActionTags.RESENT_EMAIL_CONFIRMATION_LINK,
            null,
            request.Email,
            null,
            userContext?.IpAddress,
            null,
            null,
            null,
            AuditSeverity.Information
        );
        return true;
    }
}
