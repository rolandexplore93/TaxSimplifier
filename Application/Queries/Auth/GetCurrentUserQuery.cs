using Application.Common.Logging;
using Application.DTOs.User;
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
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ITaxFilingProfileDataRepository _taxFilingProfileDataRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ILoggerManager _loggerManager;

    public GetCurrentUserQueryHandler(
        IUserIdentityService userIdentityService,
        ISubscriptionRepository subscriptionRepository,
        IServiceIntentRepository serviceIntentRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ITaxFilingProfileDataRepository taxFilingProfileDataRepository,
        IFMTClassRepository fmtClassRepository,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _subscriptionRepository = subscriptionRepository;
        _serviceIntentRepository = serviceIntentRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _taxFilingProfileDataRepository = taxFilingProfileDataRepository;
        _fmtClassRepository = fmtClassRepository;
        _loggerManager = loggerManager;
    }

    public async Task<UserDto?> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        //_loggerManager.LogInfo("Getting current user details for userId: {UserId}", request.UserId);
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
                userDto.PendingServiceIntentStatus = pendingServiceIntent.Status.ToString();
            }

            // Build tax profile info from TaxFilingCases + FMTClass + TaxFilingProfileData
            var taxFilingCases = (await _taxFilingCaseRepository.GetByUserIdAsync(request.UserId)).ToList();

            if (taxFilingCases.Count > 0)
            {
                var fmtClassIds = taxFilingCases.Select(c => c.FMTClassId).Distinct();
                var fmtClasses = await _fmtClassRepository.GetByIdsAsync(fmtClassIds, cancellationToken);
                var fmtClassDict = fmtClasses.ToDictionary(f => f.Id);

                var caseIds = taxFilingCases.Select(c => c.Id).ToHashSet();
                var profileDataList = await _taxFilingProfileDataRepository.FindAsync(
                    p => caseIds.Contains(p.TaxFilingCaseId), cancellationToken);
                var profileDataDict = profileDataList.ToDictionary(p => p.TaxFilingCaseId);

                userDto.TaxProfileInfo = taxFilingCases.Select(c =>
                {
                    fmtClassDict.TryGetValue(c.FMTClassId, out var fmtClass);
                    profileDataDict.TryGetValue(c.Id, out var profile);

                    return new TaxProfileInfoDto
                    {
                        TaxFilingCaseId = c.Id,
                        TaxCategoryName = fmtClass?.TaxCategoryName,
                        InternalReferenceNo = c.InternalReferenceNo,
                        NIN = profile?.NIN,
                        CACRegistrationNo = profile?.CACRegistrationNo,
                        TIN = profile?.TIN,
                        Address = profile != null
                            ? string.Join(", ", new[] { profile.Address, profile.City, profile.State, profile.Country, profile.ZipCode }
                                .Where(s => !string.IsNullOrWhiteSpace(s)))
                            : null
                    };
                }).ToList();
            }
        }

        return userDto;
    }
}
