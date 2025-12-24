using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Users;

/// <summary>
/// Command to deactivate/soft delete a user (Admin operation)
/// </summary>
[Authorize(AuthorizationMethod.Delete, AuthorizationResource.Users)]
public class DeactivateUserCommand : IRequest<Unit>
{
    [Required(ErrorMessage = "User ID is required")]
    public Guid UserId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class DeactivateUserCommandValidator : AbstractValidator<DeactivateUserCommand>
{
    public DeactivateUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}

public class DeactivateUserCommandHandler : IRequestHandler<DeactivateUserCommand, Unit>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public DeactivateUserCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Deactivating user: {UserId}", request.UserId);

        try
        {
            // Get user
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
                throw new Exception("The specified user does not exist");
            }

            // Check if user has Admin role (cannot deactivate Admin users)
            if (user.Roles.Contains("Admin"))
            {
                _loggerManager.LogWarning("Attempt to deactivate Admin user: {UserId}", request.UserId);
                throw new Exception("Admin users cannot be deactivated through this endpoint");
            }

            // Soft delete user
            await _userIdentityService.DeactivateUserAsync(request.UserId);

            _loggerManager.LogInfo("User deactivated successfully: {UserId}", request.UserId);

            await _auditService.LogAsync(
                AuditActionTags.USER_DEACTIVATED,
                request.UserId,
                null,
                null,
                null,
                null,
                null,
                null,
                AuditSeverity.Warning
            );

            return Unit.Value;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to deactivate user: {UserId}", ex, request.UserId);
            throw;
        }
    }
}
