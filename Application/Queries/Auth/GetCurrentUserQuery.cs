using Application.Common.Logging;
using Application.Common.Models;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Queries.Auth;

// User can only get their own details (owner access)
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Users, AllowOwnerAccess = true)]
public class GetCurrentUserQuery : IRequest<UserDto?>
{
    public Guid UserId { get; set; }
}

public class GetCurrentUserQueryValidator : AbstractValidator<GetCurrentUserQuery>
{
    public GetCurrentUserQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEqual(Guid.Empty)
            .WithMessage("User ID cannot be empty");
    }
}

public class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, UserDto?>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public GetCurrentUserQueryHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<UserDto?> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Getting current user details for userId: {UserId}", request.UserId);

        return await _userIdentityService.GetUserByIdAsync(request.UserId);
    }
}
