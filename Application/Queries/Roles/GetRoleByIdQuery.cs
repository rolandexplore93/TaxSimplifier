using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Queries.Roles;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Roles)]
public class GetRoleByIdQuery : IRequest<GetRoleByIdResult?>
{
    public Guid RoleId { get; set; }
}

public class GetRoleByIdResult
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public bool IsSystemRole { get; set; }
    public int UserCount { get; set; }
}

public class GetRoleByIdQueryValidator : AbstractValidator<GetRoleByIdQuery>
{
    public GetRoleByIdQueryValidator()
    {
        RuleFor(x => x.RoleId)
            .NotEmpty();
    }
}

public class GetRoleByIdQueryHandler : IRequestHandler<GetRoleByIdQuery, GetRoleByIdResult?>
{
    private readonly IRoleManagementService _roleManagementService;

    public GetRoleByIdQueryHandler(IRoleManagementService roleManagementService)
    {
        _roleManagementService = roleManagementService;
    }

    public async Task<GetRoleByIdResult?> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var serviceResult = await _roleManagementService.GetRoleByIdAsync(request.RoleId);

        if (serviceResult == null)
        {
            return null;
        }

        return new GetRoleByIdResult
        {
            Id = serviceResult.Id,
            Name = serviceResult.Name,
            IsSystemRole = serviceResult.IsSystemRole,
            UserCount = serviceResult.UserCount
        };
    }
}
