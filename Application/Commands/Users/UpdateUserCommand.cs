using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Users;

/// <summary>
/// Command to update user details (Admin/Staff operation)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users)]
public class UpdateUserCommand : IRequest<UpdateUserResult>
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
}

public class UpdateUserResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool EmailChanged { get; set; }
    public string? NewEmail { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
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

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, UpdateUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public UpdateUserCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<UpdateUserResult> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Updating user: {UserId}", request.UserId);

        try
        {
            // Get existing user
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
                return new UpdateUserResult
                {
                    Success = false,
                    Message = "User not found",
                    Errors = new[] { "The specified user does not exist" }
                };
            }

            var emailChanged = false;
            var newEmail = user.Email;

            // Update fields if provided
            var updateResult = await _userIdentityService.UpdateUserAsync(
                userId: request.UserId,
                firstName: request.FirstName,
                lastName: request.LastName,
                phoneNumber: request.PhoneNumber,
                email: request.Email
            );

            if (!updateResult.Succeeded)
            {
                _loggerManager.LogWarning("User update failed for {UserId}: {Errors}",
                    request.UserId,
                    string.Join(", ", updateResult.Errors));

                return new UpdateUserResult
                {
                    Success = false,
                    Message = "User update failed",
                    Errors = updateResult.Errors
                };
            }

            // Check if email was changed
            if (!string.IsNullOrWhiteSpace(request.Email) && request.Email != user.Email)
            {
                emailChanged = true;
                newEmail = request.Email;
                _loggerManager.LogInfo("Email changed for user {UserId}. New email: {Email}. Confirmation required.",
                     request.UserId, newEmail);
            }

            var message = emailChanged
                ? "User updated successfully. Email confirmation required for the new email address."
                : "User updated successfully";

            _loggerManager.LogInfo("User updated successfully: {UserId}", request.UserId);

            return new UpdateUserResult
            {
                Success = true,
                Message = message,
                EmailChanged = emailChanged,
                NewEmail = emailChanged ? newEmail : null
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error updating user {UserId}", ex, request.UserId);
            return new UpdateUserResult
            {
                Success = false,
                Message = "An error occurred while updating the user",
                Errors = new[] { ex.Message }
            };
        }
    }
}
