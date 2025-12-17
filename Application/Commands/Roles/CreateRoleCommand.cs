using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Roles;

/// <summary>
/// Command to create a new role
/// This class now serves as BOTH the DTO and Command (eliminating CreateRoleRequest duplication)
/// </summary>
[Authorize(AuthorizationMethod.Write, AuthorizationResource.Roles)]
public class CreateRoleCommand : IRequest<CreateRoleResult>
{
    [Required]
    [MinLength(2)]
    [MaxLength(50)]
    [RegularExpression("^[a-zA-Z0-9_-]+$", ErrorMessage = "Role name can only contain letters, numbers, hyphens, and underscores")]
    public string Name { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }
}

public class CreateRoleResult
{
    public Guid RoleId { get; set; }
    public string Name { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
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

    public CreateRoleCommandHandler(IRoleManagementService roleManagementService)
    {
        _roleManagementService = roleManagementService;
    }

    public async Task<CreateRoleResult> Handle(CreateRoleCommand request, CancellationToken cancellationToken)
    {
        var serviceResult = await _roleManagementService.CreateRoleAsync(request.Name);

        return new CreateRoleResult
        {
            RoleId = serviceResult.RoleId,
            Name = serviceResult.Name,
            Success = serviceResult.Success,
            Message = serviceResult.Message,
            Errors = serviceResult.Errors
        };
    }
}
