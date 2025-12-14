using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Commands.Roles;

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.Roles)]
public class DeleteRoleCommand : IRequest<DeleteRoleResult>
{
    public Guid RoleId { get; set; }
}

public class DeleteRoleResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class DeleteRoleCommandValidator : AbstractValidator<DeleteRoleCommand>
{
    public DeleteRoleCommandValidator()
    {
        RuleFor(x => x.RoleId)
          .NotEmpty();
    }
}

public class DeleteRoleCommandHandler : IRequestHandler<DeleteRoleCommand, DeleteRoleResult>
{
    private readonly IRoleManagementService _roleManagementService;

    public DeleteRoleCommandHandler(IRoleManagementService roleManagementService)
    {
        _roleManagementService = roleManagementService;
    }

    public async Task<DeleteRoleResult> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var serviceResult = await _roleManagementService.DeleteRoleAsync(request.RoleId);

        return new DeleteRoleResult
        {
            Success = serviceResult.Success,
            Message = serviceResult.Message,
            Errors = serviceResult.Errors
        };
    }
}
