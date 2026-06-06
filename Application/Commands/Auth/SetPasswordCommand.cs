using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Auth;

public class SetPasswordCommand : IRequest<Unit>
{
    [Required]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")]
    [MaxLength(100)]
    public string NewPassword { get; set; }

    [Required]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
    public string ConfirmPassword { get; set; }
}

public class SetPasswordCommandValidator : AbstractValidator<SetPasswordCommand>
{
    public SetPasswordCommandValidator()
    {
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

public class SetPasswordCommandHandler : IRequestHandler<SetPasswordCommand, Unit>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public SetPasswordCommandHandler(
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

    public async Task<Unit> Handle(SetPasswordCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var currentUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: "This action cannot be completed. Please click on the invite link sent to your email again.",
            logMessage: "CreateUser: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        _loggerManager.LogInfo("Password set attempt for userId: {UserId}", currentUserId);

        await _userIdentityService.SetUserPasswordAsync(currentUserId, request.NewPassword);

        _loggerManager.LogInfo("Password set successful for userId: {UserId}", currentUserId);

        await _auditService.LogAsync(
            Domain.Enums.AuditActionTags.PASSWORD_SET_SUCCESS,
            currentUserId,
            null,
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
