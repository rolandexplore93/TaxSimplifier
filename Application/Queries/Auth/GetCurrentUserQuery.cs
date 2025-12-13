using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Queries.Auth;

// User can only get their own details (owner access)
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Users, AllowOwnerAccess = true)]
public class GetCurrentUserQuery : IRequest<UserDetailsResult?>
{
    public Guid UserId { get; set; }
}

public class GetCurrentUserQueryValidator : AbstractValidator<GetCurrentUserQuery>
{
    public GetCurrentUserQueryValidator()
    {
        RuleFor(x => x.UserId)
        .NotEmpty();
    }
}

public class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, UserDetailsResult?>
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

    public async Task<UserDetailsResult?> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var user = await _userIdentityService.GetUserByIdAsync(request.UserId);

            if (user == null)
            {
                _loggerManager.LogWarning("User not found: {UserId}", request.UserId);
            }

            return user;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error retrieving user {UserId}", ex, request.UserId);
            return null;
        }
    }
}
