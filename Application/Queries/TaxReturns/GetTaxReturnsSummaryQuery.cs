using Application.Common.Logging;
using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using Domain.Helpers;
using MediatR;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetTaxReturnsSummaryQuery : IRequest<GetTaxReturnsSummaryResult>
{
}

public class GetTaxReturnsSummaryQueryHandler : IRequestHandler<GetTaxReturnsSummaryQuery, GetTaxReturnsSummaryResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ITaxFilingProfileDataRepository _profileDataRepository;
    private readonly ISubscriptionBillingRepository _subscriptionBillingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public GetTaxReturnsSummaryQueryHandler(
        ISubscriptionRepository subscriptionRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFMTClassRepository fmtClassRepository,
        ITaxFilingProfileDataRepository profileDataRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _fmtClassRepository = fmtClassRepository;
        _profileDataRepository = profileDataRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetTaxReturnsSummaryResult> Handle(GetTaxReturnsSummaryQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTaxReturnsSummary: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var subscriptions = await _subscriptionRepository.GetUserSubscriptionsAsync(userId);

        if (!subscriptions.Any())
        {
            _logger.LogInfo("No tax returns found for user {UserId}", userId);
            return new GetTaxReturnsSummaryResult
            {
                TaxReturnsByYear = new List<TaxReturnYearGroup>(),
                TotalProfiles = 0
            };
        }

        var taxProfiles = new List<(int TaxYear, TaxProfileSummary Profile)>();

        foreach (var subscription in subscriptions)
        {
            var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(subscription.Id);
            var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
            var nextBilling = await _subscriptionBillingRepository.GetNextDueBillingAsync(subscription.Id);

            var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)(fmtClass?.TaxReturnsPackageKey ?? 0));
            var profileType = categoryGroup switch
            {
                TaxCategoryName.PIT_Individuals => "Individual",
                TaxCategoryName.PIT_Business => "Business",
                TaxCategoryName.CIT_LLC => "LLC",
                TaxCategoryName.CIT_PLC => "PLC",
                TaxCategoryName.NGO_GTE => "NGO (Ltd by Guarantee)",
                TaxCategoryName.NGO_IT => "NGO (Inc. Trustees)",
                _ => "Unknown"
            };

            Domain.Entities.TaxFilingProfileData? profileData = null;
            if (taxFilingCase != null)
            {
                profileData = await _profileDataRepository.FirstOrDefaultAsync(p => p.TaxFilingCaseId == taxFilingCase.Id, cancellationToken);
            }

            var profile = new TaxProfileSummary
            {
                TaxFilingCaseId = taxFilingCase?.Id ?? Guid.Empty,
                InternalReferenceNo = taxFilingCase?.InternalReferenceNo ?? "Pending",
                TaxCategoryName = fmtClass?.TaxCategoryName ?? "N/A",
                ProfileType = profileType,
                NIN = profileData?.NIN,
                TIN = profileData?.TIN,
                CACRegistrationNo = profileData?.CACRegistrationNo,
                PlanType = DisplayNameHelper.GetPlanTypeDisplayName(subscription.PlanType),
                SubscriptionStatus = DisplayNameHelper.GetSubscriptionStatusDisplayName(subscription.SubscriptionStatus),
                SubscriptionBalance = await GetSubscriptionBalanceAsync(subscription.Id),
                TaxFilingStatus = taxFilingCase != null
                    ? DisplayNameHelper.GetTaxFilingStatusDisplayName(taxFilingCase.TaxFilingStatus)
                    : DisplayNameHelper.GetTaxFilingStatusDisplayName(TaxFilingStatus.NotStarted),
                ActivatedOn = taxFilingCase?.CreatedAt,
                NextPaymentDueDate = nextBilling?.NextPaymentDueAt,
                FMTClassName = fmtClass?.ClassName ?? "N/A"
            };

            if (profileData != null && !string.IsNullOrWhiteSpace(profileData.Address))
            {
                profile.Address = new ProfileDataAddressResult
                {
                    Address = profileData.Address,
                    City = profileData.City!,
                    State = profileData.State!,
                    Country = profileData.Country!,
                    ZipCode = profileData.ZipCode
                };
            }

            taxProfiles.Add((subscription.TaxYear, profile));
        }

        var currentYear = DateTime.UtcNow.Year;

        // Group by year and order: current year first, then descending
        var taxReturnsByYear = taxProfiles
            .GroupBy(x => x.TaxYear)
            .OrderByDescending(g => g.Key == currentYear ? int.MaxValue : g.Key)
            .Select(g => new TaxReturnYearGroup
            {
                TaxYear = g.Key,
                TaxProfiles = g.Select(x => x.Profile).ToList()
            })
            .ToList();

        return new GetTaxReturnsSummaryResult
        {
            TaxReturnsByYear = taxReturnsByYear,
            TotalProfiles = taxProfiles.Count
        };
    }

    private async Task<decimal> GetSubscriptionBalanceAsync(Guid subscriptionId)
    {
        var unpaidBillings = await _subscriptionBillingRepository.GetUnpaidBillingsAsync(subscriptionId);
        return unpaidBillings.Sum(x => x.BalanceRemaining);
    }
}
