using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Users;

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

    [Required(ErrorMessage = "Phone number is required")]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Country code is required")]
    [MaxLength(5)]
    public string? CountryCode { get; set; }

    /// <summary>
    /// Admin role cannot be assigned through this endpoint.
    /// </summary>
    [Required(ErrorMessage = "Role is required")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public UserRole Role { get; set; }

    /// <summary>
    /// If true, email confirmation is not required (for staff accounts)
    /// </summary>
    public bool SkipEmailConfirmation { get; set; } = false;
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class CreateUserResult
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool EmailConfirmed { get; set; }
}

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    private static readonly UserRole[] AllowedRoles = new[]
    {
        UserRole.TaxPayer,
        UserRole.TaxExpertLead,
        UserRole.TaxExpert,
        UserRole.Sales,
        UserRole.Developer,
        UserRole.Support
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
            .NotEmpty()
            .WithMessage("Phone number is required")
            .Matches(@"^\d+$")
            .WithMessage("Phone number must contain only digits")
            .MinimumLength(7)
            .MaximumLength(15);

        RuleFor(x => x.CountryCode)
            .NotEmpty()
            .WithMessage("Country code is required")
            .Matches(@"^\d{1,4}$")
            .WithMessage("Country code must be 1-4 digits");

        RuleFor(x => x.Role)
            .IsInEnum()
            .WithMessage("Invalid role specified")
            .Must(role => AllowedRoles.Contains(role))
            .WithMessage($"Role must be one of: {string.Join(", ", AllowedRoles.Select(r => r.ToString()))}. Admin role cannot be assigned through this endpoint.");
    }
}

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, CreateUserResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;
    private readonly ICurrentUserService _currentUserService;

    public CreateUserCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager,
        ICurrentUserService currentUserService)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
        _currentUserService = currentUserService;
    }

    public async Task<CreateUserResult> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var currentUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "CreateUser: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        // Only Admin can perform this operation.
        var checkRoles = new[] { UserRole.Admin.ToString() };
        var hasRequiredRole = userContext.Roles?.Any(r => checkRoles.Contains(r)) ?? false;
        if (!hasRequiredRole)
        {
            throw new DomainException(
                userMessage: "Access Denied! You cannot access this resource.",
                logMessage: $"CreateUser: User {currentUserId} attempted user creation without Admin role",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var roleString = request.Role.ToString();
        _loggerManager.LogInfo("Creating user with email: {Email}, Role: {Role}", request.Email, roleString);

        var userId = await _userIdentityService.CreateUserWithRoleAsync(
            request.Email,
            request.Password,
            request.FirstName,
            request.LastName,
            request.PhoneNumber,
            request.CountryCode,
            roleString,
            request.SkipEmailConfirmation
        );

        var user = await _userIdentityService.GetUserByIdAsync(userId);
        if (user == null)
        {
            throw new InvalidOperationException("User created but unable to retrieve created user");
        }

        _loggerManager.LogInfo("User created successfully: {Email} with role {Role}", request.Email, roleString);

        return new CreateUserResult
        {
            UserId = user.UserId,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}",
            Role = roleString,
            EmailConfirmed = request.SkipEmailConfirmation || user.EmailConfirmed
        };
    }
}
