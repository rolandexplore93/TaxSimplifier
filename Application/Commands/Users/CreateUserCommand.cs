using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Users;

/// <summary>
/// Command to create a new user with specific role (Admin/Staff operation)
/// This is different from RegisterUserCommand which creates TaxPayer users only
/// </summary>
[Authorize(AuthorizationMethod.Write, AuthorizationResource.Users)]
public class CreateUserCommand : IRequest<CreateUserResult>
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required")]
    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters")]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Invalid phone number format")]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Role is required")]
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// If true, email confirmation is not required (for staff accounts)
    /// </summary>
    public bool SkipEmailConfirmation { get; set; } = false;
}

public class CreateUserResult
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    private static readonly string[] AllowedRoles = new[]
    {
        "TaxPayer",
        "TaxExpertLead",
        "TaxExpert",
        "Sales",
        "Developer",
        "Support"
    };

    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
        .EmailAddress()
            .MaximumLength(255);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(100)
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches(@"[0-9]").WithMessage("Password must contain at least one number")
            .Matches(@"[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character");

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(100);

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^\+?[1-9]\d{1,14}$")
            .When(x => !string.IsNullOrEmpty(x.PhoneNumber))
            .WithMessage("Phone number must be in valid international format");

        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(role => AllowedRoles.Contains(role))
            .WithMessage($"Role must be one of: {string.Join(", ", AllowedRoles)}. Admin role cannot be assigned through this endpoint.");
    }
}

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, CreateUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public CreateUserCommandHandler(
     IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<CreateUserResult> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Creating user with email: {Email}, Role: {Role}", request.Email, request.Role);

        try
        {
            // Check if user already exists
            var existingUser = await _userIdentityService.GetUserByEmailAsync(request.Email);
            if (existingUser != null)
            {
                _loggerManager.LogWarning("User creation failed: Email {Email} already exists", request.Email);
                return new CreateUserResult
                {
                    Success = false,
                    Message = "User creation failed",
                    Errors = new[] { "A user with this email already exists" }
                };
            }

            // Create user
            var createResult = await _userIdentityService.CreateUserAsync(
                email: request.Email,
                password: request.Password,
                firstName: request.FirstName,
                lastName: request.LastName,
                phoneNumber: request.PhoneNumber,
                role: request.Role,
                skipEmailConfirmation: request.SkipEmailConfirmation
            );

            if (!createResult.Succeeded)
            {
                _loggerManager.LogWarning("User creation failed for {Email}: {Errors}",
                    request.Email,
                    string.Join(", ", createResult.Errors));

                return new CreateUserResult
                {
                    Success = false,
                    Message = "User creation failed",
                    Errors = createResult.Errors
                };
            }

            var user = await _userIdentityService.GetUserByEmailAsync(request.Email);
            if (user == null)
            {
                _loggerManager.LogWarning("User created but not found: {Email}", request.Email);
                return new CreateUserResult
                {
                    Success = false,
                    Message = "User creation completed but verification failed",
                    Errors = new[] { "Unable to retrieve created user" }
                };
            }

            _loggerManager.LogInfo("User created successfully: {Email} with role {Role}", request.Email, request.Role);

            return new CreateUserResult
            {
                Success = true,
                UserId = user.Id,
                Email = user.Email,
                FullName = $"{user.FirstName} {user.LastName}",
                Role = request.Role,
                EmailConfirmed = request.SkipEmailConfirmation || user.EmailConfirmed,
                Message = request.SkipEmailConfirmation
                ? "User created successfully"
                : "User created successfully. Email confirmation required."
            };
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error creating user {Email}", ex, request.Email);
            return new CreateUserResult
            {
                Success = false,
                Message = "An error occurred while creating the user",
                Errors = new[] { ex.Message }
            };
        }
    }
}
