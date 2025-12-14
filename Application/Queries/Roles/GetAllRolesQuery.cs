using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Queries.Roles;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Roles)]
public class GetAllRolesQuery : IRequest<GetAllRolesResult>
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class GetAllRolesResult
{
    public IEnumerable<RoleDto> Roles { get; set; } = new List<RoleDto>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}

public class RoleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public bool IsSystemRole { get; set; }
    public int UserCount { get; set; }
}

public class GetAllRolesQueryValidator : AbstractValidator<GetAllRolesQuery>
{
    public GetAllRolesQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0);

        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(100);
    }
}

public class GetAllRolesQueryHandler : IRequestHandler<GetAllRolesQuery, GetAllRolesResult>
{
    private readonly IRoleManagementService _roleManagementService;

    public GetAllRolesQueryHandler(IRoleManagementService roleManagementService)
    {
        _roleManagementService = roleManagementService;
    }

    public async Task<GetAllRolesResult> Handle(GetAllRolesQuery request, CancellationToken cancellationToken)
    {
        var serviceResult = await _roleManagementService.GetAllRolesAsync(request.PageNumber, request.PageSize);

        return new GetAllRolesResult
        {
            Roles = serviceResult.Roles.Select(r => new RoleDto
            {
                Id = r.Id,
                Name = r.Name,
                IsSystemRole = r.IsSystemRole,
                UserCount = r.UserCount
            }),
            TotalCount = serviceResult.TotalCount,
            PageNumber = serviceResult.PageNumber,
            PageSize = serviceResult.PageSize
        };
    }
}
