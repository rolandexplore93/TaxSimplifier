using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Users;

/// <summary>
/// Command to update user details (Admin/Staff operation)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users)]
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
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [EmailAddress(ErrorMessage = "Invalid email format")]
    [MaxLength(255)]
    public string? Email { get; set; }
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
            .Matches(@"^\+?[1-9]\d{1,14}$")
            .When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage("Phone number must be in valid international format");

        RuleFor(x => x.Email)
            .EmailAddress()
            .MaximumLength(255)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

            // At least one field must be provided
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.FirstName) ||
            !string.IsNullOrWhiteSpace(x.LastName) ||
            !string.IsNullOrWhiteSpace(x.PhoneNumber) ||
            !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("At least one field must be provided for update");
    }
}

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, Unit>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;
    private readonly IAuditService _auditService;

    public UpdateUserCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager,
        IAuditService auditService)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Updating user: {UserId}", request.UserId);

        try
        {
            // Get existing user
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
                return Unit.Value;
            }

            var emailChanged = false;
            var newEmail = user.Email;

            // Update fields if provided
            await _userIdentityService.UpdateUserAsync(
                request.UserId,
                request.FirstName,
                request.LastName,
                request.PhoneNumber,
                request.Email
            );

            _loggerManager.LogInfo("User updated successfully: {UserId}", request.UserId);

            return Unit.Value;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Failed to update user: {UserId}", ex, request.UserId);
            throw;
        }
    }
}
