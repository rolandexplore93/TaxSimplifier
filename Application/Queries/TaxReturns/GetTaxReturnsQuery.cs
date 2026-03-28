using Application.Common.Logging;
using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using MediatR;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetTaxReturnsQuery : IRequest<GetTaxReturnsResult>
{
}

public class GetTaxReturnsQueryHandler : IRequestHandler<GetTaxReturnsQuery, GetTaxReturnsResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ISubscriptionBillingRepository _subscriptionBillingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public GetTaxReturnsQueryHandler(
        ISubscriptionRepository subscriptionRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFMTClassRepository fmtClassRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _fmtClassRepository = fmtClassRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetTaxReturnsResult> Handle(GetTaxReturnsQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "GetTaxReturns: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var subscriptions = await _subscriptionRepository.GetUserSubscriptionsAsync(userId);

        if (!subscriptions.Any())
        {
            _logger.LogInfo("No tax returns found for user {UserId}", userId);
            return new GetTaxReturnsResult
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

            var profile = new TaxProfileSummary
            {
                TaxFilingCaseId = taxFilingCase?.Id ?? Guid.Empty,
                InternalReferenceNo = taxFilingCase?.InternalReferenceNo ?? "Pending",
                TaxCategoryName = fmtClass?.TaxCategoryName ?? "N/A",
                PlanType = subscription.PlanType.ToString(),
                SubscriptionStatus = subscription.SubscriptionStatus.ToString(),
                SubscriptionBalance = await GetSubscriptionBalanceAsync(subscription.Id),
                TaxFilingStatus = taxFilingCase?.TaxFilingStatus.ToString() ?? TaxFilingStatus.NotStarted.ToString(),
                NextPaymentDueDate = nextBilling?.NextPaymentDueAt,
                FMTClassName = fmtClass?.ClassName ?? "N/A"
            };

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

        return new GetTaxReturnsResult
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
