using Application.Common.Logging;
using Application.Common.Models;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using MediatR;

namespace Application.Queries.Users;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Users)]
public class GetAllUsersQuery : IRequest<IEnumerable<UserDto>>
{
}

public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, IEnumerable<UserDto>>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public GetAllUsersQueryHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<IEnumerable<UserDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Fetching all users");

        return await _userIdentityService.GetAllUsersAsync();
    }
}
