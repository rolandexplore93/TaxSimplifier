using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Roles;

/// <summary>
/// Command to update an existing role
/// This class now serves as BOTH the DTO and Command (eliminating UpdateRoleRequest duplication)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Roles)]
public class UpdateRoleCommand : IRequest<UpdateRoleResult>
{
    [JsonIgnore]
    public Guid RoleId { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(50)]
    [RegularExpression("^[a-zA-Z0-9_-]+$", ErrorMessage = "Role name can only contain letters, numbers, hyphens, and underscores")]
    public string Name { get; set; }
}

public class UpdateRoleResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.RoleId)
            .NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty()
            .MinimumLength(2)
            .MaximumLength(50)
            .Matches("^[a-zA-Z0-9_-]+$")
            .WithMessage("Role name can only contain letters, numbers, hyphens, and underscores");
    }
}

public class UpdateRoleCommandHandler : IRequestHandler<UpdateRoleCommand, UpdateRoleResult>
{
    private readonly IRoleManagementService _roleManagementService;

    public UpdateRoleCommandHandler(IRoleManagementService roleManagementService)
    {
        _roleManagementService = roleManagementService;
    }

    public async Task<UpdateRoleResult> Handle(UpdateRoleCommand request, CancellationToken cancellationToken)
    {
        var serviceResult = await _roleManagementService.UpdateRoleAsync(request.RoleId, request.Name);

        return new UpdateRoleResult
        {
            Success = serviceResult.Success,
            Message = serviceResult.Message,
            Errors = serviceResult.Errors
        };
    }
}
