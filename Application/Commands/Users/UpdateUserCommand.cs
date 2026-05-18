using Application.Common.Logging;
using Application.Common.Validators;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Users;

/// <summary>
/// Command to update user details (Admin/Staff operation)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users, AllowOwnerAccess = true)]
public class UpdateUserCommand : IRequest<Unit>
{

    [JsonIgnore]
    public Guid UserId { get; set; }

    [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters")]
    [MaxLength(100)]
    public string? LastName { get; set; }

    [Phone(ErrorMessage = "Invalid phone number format")]
    [MaxLength(16)]
    public string? PhoneNumber { get; set; }

    [EmailAddress(ErrorMessage = "Invalid email format")]
    [MaxLength(255)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? TIN { get; set; }

    [MaxLength(20)]
    public string? NIN { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.FirstName)
            .MinimumLength(2)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.FirstName));

        RuleFor(x => x.LastName)
            .MinimumLength(2)
            .MaximumLength(100)
            .When(x => !string.IsNullOrWhiteSpace(x.LastName));

        RuleFor(x => x.PhoneNumber)
            .IsValidOptionalE164PhoneNumber()
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber));

        RuleFor(x => x.Email)
            .EmailAddress()
            .MaximumLength(255)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.TIN)
            .Matches(@"^\d{8,20}$")
            .When(x => !string.IsNullOrWhiteSpace(x.TIN))
            .WithMessage("TIN must be 8-20 digits");

        RuleFor(x => x.NIN)
            .Matches(@"^\d{11}$")
            .When(x => !string.IsNullOrWhiteSpace(x.NIN))
            .WithMessage("NIN must be 11 digits");

        // At least one field must be provided
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.FirstName) ||
                !string.IsNullOrWhiteSpace(x.LastName) ||
                !string.IsNullOrWhiteSpace(x.PhoneNumber) ||
                !string.IsNullOrWhiteSpace(x.Email) ||
                !string.IsNullOrWhiteSpace(x.TIN) ||
                !string.IsNullOrWhiteSpace(x.NIN))
            .WithMessage("At least one field must be provided for update");
    }
}

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, Unit>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUserService;

    public UpdateUserCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager,
        IAuditService auditService,
        ICurrentUserService currentUserService)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
        _auditService = auditService;
        _currentUserService = currentUserService;
    }

    public async Task<Unit> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Updating user: {UserId}", request.UserId);

        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        try
        {
            await _userIdentityService.UpdateUserAsync(
                request.UserId,
                request.FirstName,
                request.LastName,
                request.PhoneNumber,
                request.Email,
                request.TIN,
                request.NIN
            );

            _loggerManager.LogInfo("User updated successfully: {UserId}", request.UserId);

            await _auditService.LogWithPayloadAsync(
                AuditActionTags.USER_PROFILE_UPDATED,
                userId: userContext?.UserId ?? request.UserId,
                userEmail: userContext?.Email,
                userRoles: userContext?.Roles?.ToList(),
                ipAddress: userContext?.IpAddress,
                requestPayload: new
                {
                    TargetUserId = request.UserId,
                    request.FirstName,
                    request.LastName,
                    request.PhoneNumber,
                    request.Email,
                    request.TIN,
                    request.NIN
                },
                severity: AuditSeverity.Information);

            return Unit.Value;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to update user: {UserId}", ex, request.UserId);
            throw;
        }
    }
}
