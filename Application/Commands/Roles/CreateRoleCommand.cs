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

namespace Application.Commands.Roles;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Roles)]
public class CreateRoleCommand : IRequest<CreateRoleResult>
{
    [Required]
    [MinLength(2)]
    [MaxLength(50)]
    [RegularExpression("^[a-zA-Z0-9_-]+$", ErrorMessage = "Role name can only contain letters, numbers, hyphens, and underscores")]
    public string Name { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class CreateRoleResult
{
    public Guid RoleId { get; set; }
    public string Name { get; set; }
}

public class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(50)
            .Matches("^[a-zA-Z0-9_-]+$")
            .WithMessage("Role name can only contain letters, numbers, hyphens, and underscores");
    }
}

public class CreateRoleCommandHandler : IRequestHandler<CreateRoleCommand, CreateRoleResult>
{
    private readonly IRoleManagementService _roleManagementService;
    private readonly ICurrentUserService _currentUserService;

    public CreateRoleCommandHandler(
        IRoleManagementService roleManagementService,
        ICurrentUserService currentUserService)
    {
        _roleManagementService = roleManagementService;
        _currentUserService = currentUserService;
    }

    public async Task<CreateRoleResult> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var currentUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "AssignTaxExpert: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        // Only Admin can perform this operation.
        var checkRoles = new[] { UserRole.Admin.ToString() };
        var hasRequiredRole = userContext.Roles?.Any(r => checkRoles.Contains(r)) ?? false;
        if (!hasRequiredRole)
        {
            throw new DomainException(
                userMessage: "Access Denied! You cannot access this resource.",
                logMessage: $"AssignTaxExpert: User {currentUserId} attempted assignment without TEL or Admin role",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var serviceResult = await _roleManagementService.CreateRoleAsync(request.Name);
        return new CreateRoleResult
        {
            RoleId = serviceResult.RoleId,
            Name = serviceResult.Name
        };
    }
}
