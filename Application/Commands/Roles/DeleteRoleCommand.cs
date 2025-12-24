using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Commands.Roles;

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.Roles)]
public class DeleteRoleCommand : IRequest<Unit>
{
    public Guid RoleId { get; set; }
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class DeleteRoleCommandValidator : AbstractValidator<DeleteRoleCommand>
{
    public DeleteRoleCommandValidator()
    {
        RuleFor(x => x.RoleId)
          .NotEmpty();
    }
}

public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, Unit>
{
    private readonly IRoleManagementService _roleManagementService;

    public DeleteRoleCommandHandler(IRoleManagementService roleManagementService)
    {
        _roleManagementService = roleManagementService;
    }

    public async Task<Unit> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        await _roleManagementService.DeleteRoleAsync(request.RoleId);
        return Unit.Value;
    }
}
