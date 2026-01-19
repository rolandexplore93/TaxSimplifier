using Application.Common.Logging;
using Application.Common.Models;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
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
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ILoggerManager _loggerManager;

    public GetCurrentUserQueryHandler(
        IUserIdentityService userIdentityService,
        ISubscriptionRepository subscriptionRepository,
        IServiceIntentRepository serviceIntentRepository,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _subscriptionRepository = subscriptionRepository;
        _serviceIntentRepository = serviceIntentRepository;
        _loggerManager = loggerManager;
    }

    public async Task<UserDto?> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Getting current user details for userId: {UserId}", request.UserId);

        var userDto = await _userIdentityService.GetUserByIdAsync(request.UserId);

        if (userDto != null)
        {
            var subscriptions = await _subscriptionRepository.GetUserSubscriptionsAsync(request.UserId);
            userDto.TotalTaxReturnsSubscriptions = subscriptions.Count();

            // Check for pending ServiceIntent (user registered with intent but hasn't completed payment)
            var pendingServiceIntent = await _serviceIntentRepository.GetPendingByUserIdAsync(request.UserId);
            if (pendingServiceIntent != null && pendingServiceIntent.Status == ServiceIntentStatus.Pending)
            {
                userDto.PendingServiceIntentId = pendingServiceIntent.Id;
            }
        }

        return userDto;
    }
}
