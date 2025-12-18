using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Users;

/// <summary>
/// Command to deactivate/soft delete a user (Admin operation)
/// </summary>
[Authorize(AuthorizationMethod.Delete, AuthorizationResource.Users)]
public class DeactivateUserCommand : IRequest<DeactivateUserResult>
{
    [Required]
    public Guid UserId { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class DeactivateUserResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<string> Errors { get; set; } = new List<string>();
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

public class DeactivateUserCommandHandler : IRequestHandler<DeactivateUserCommand, DeactivateUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public DeactivateUserCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<DeactivateUserResult> Handle(DeactivateUserCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Deactivating user: {UserId}, Reason: {Reason}",
            request.UserId,
            request.Reason ?? "Not specified");

        try
        {
            // Get user
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
                return new DeactivateUserResult
                {
                    Success = false,
                    Message = "User not found",
                    Errors = new[] { "The specified user does not exist" }
                };
            }

            // Check if user has Admin role (cannot deactivate Admin users)
            if (user.Roles.Contains("Admin"))
            {
                _loggerManager.LogWarning("Attempt to deactivate Admin user: {UserId}", request.UserId);
                return new DeactivateUserResult
                {
                    Success = false,
                    Message = "Cannot deactivate user",
                    Errors = new[] { "Admin users cannot be deactivated through this endpoint" }
                };
            }

            // Soft delete user
            var deactivateResult = await _userIdentityService.DeactivateUserAsync(request.UserId);

            if (!deactivateResult.Succeeded)
            {
                _loggerManager.LogWarning("User deactivation failed for {UserId}: {Errors}",
                     request.UserId,
                    string.Join(", ", deactivateResult.Errors));

                return new DeactivateUserResult
                {
                    Success = false,
                    Message = "User deactivation failed",
                    Errors = deactivateResult.Errors
                };
            }

            _loggerManager.LogInfo("User deactivated successfully: {UserId}", request.UserId);

            return new DeactivateUserResult
            {
                Success = true,
                Message = "User deactivated successfully"
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error deactivating user {UserId}", ex, request.UserId);
            return new DeactivateUserResult
            {
                Success = false,
                Message = "An error occurred while deactivating the user",
                Errors = new[] { ex.Message }
            };
        }
    }
}
