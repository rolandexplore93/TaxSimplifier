using Application.Common.Logging;
using Application.Common.Models;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetTaxReturnsByYearQuery : IRequest<GetTaxReturnsByYearResult>
{
    [Range(2020, 2100)]
    public int? Year { get; set; }
}

public class GetTaxReturnsByYearQueryValidator : AbstractValidator<GetTaxReturnsByYearQuery>
{
    public GetTaxReturnsByYearQueryValidator()
    {
        RuleFor(x => x.Year)
             .InclusiveBetween(2020, 2100)
        .WithMessage("Year must be between 2020 and 2100")
      .When(x => x.Year.HasValue);
    }
}

public class GetTaxReturnsByYearQueryHandler : IRequestHandler<GetTaxReturnsByYearQuery, GetTaxReturnsByYearResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ISubscriptionBillingRepository _subscriptionBillingRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public GetTaxReturnsByYearQueryHandler(
        ISubscriptionRepository subscriptionRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFMTClassRepository fmtClassRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        IBookkeepingRepository bookkeepingRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _fmtClassRepository = fmtClassRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetTaxReturnsByYearResult> Handle(GetTaxReturnsByYearQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "GetTaxReturnsByYear: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var selectedYear = request.Year ?? DateTime.UtcNow.Year;

        var subscriptions = await _subscriptionRepository.GetByUserIdAndYearAsync(userId, selectedYear);

        if (!subscriptions.Any())
        {
            _logger.LogInfo("No tax returns found for user {UserId} in year {Year}", userId, selectedYear);
            return new GetTaxReturnsByYearResult
            {
                Year = selectedYear,
                TaxProfiles = new List<TaxProfileCardResult>(),
                TotalProfiles = 0
            };
        }

        var taxProfiles = new List<TaxProfileCardResult>();

        foreach (var subscription in subscriptions)
        {
            var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(subscription.Id);
            var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
            var nextBilling = await _subscriptionBillingRepository.GetNextDueBillingAsync(subscription.Id);

            var bookkeepingEntries = taxFilingCase != null
       ? await _bookkeepingRepository.GetByTaxFilingCaseIdAsync(taxFilingCase.Id)
              : new List<Domain.Entities.Bookkeeping>();

            var totalEntries = bookkeepingEntries.Count();
            var entriesWithoutReceipts = bookkeepingEntries.Count(x => !x.IsFileUploaded);

            var profileCard = new TaxProfileCardResult
            {
                Id = subscription.Id,
                ReferenceNumber = taxFilingCase?.InternalReferenceNo ?? "Pending",
                Type = GetServiceTypeKey(subscription.ServiceType, subscription.FMTClassId),
                TypeDisplayName = GetServiceTypeDisplayName(subscription.ServiceType, fmtClass?.ClassName),
                SubscriptionStatus = subscription.SubscriptionStatus.ToString(),
                SubscriptionBalance = await GetSubscriptionBalanceAsync(subscription.Id),
                TaxFilingStatus = taxFilingCase?.TaxFilingStatus.ToString() ?? TaxFilingStatus.NotStarted.ToString(),
                NextPaymentDue = nextBilling?.NextPaymentDueAt,
                FmtClass = fmtClass?.ClassName ?? "N/A",
                TaxYear = subscription.TaxYear,
                IsFreeTrial = subscription.PlanType == PlanType.FreeTrial,
                CanEdit = subscription.SubscriptionStatus == SubscriptionStatus.Active,
                HasMissingDocuments = entriesWithoutReceipts > 0,
                TotalBookkeepingEntries = totalEntries,
                EntriesWithoutReceipts = entriesWithoutReceipts
            };

            taxProfiles.Add(profileCard);
        }

        _logger.LogInfo("Retrieved {Count} tax returns for user {UserId} in year {Year}",
            taxProfiles.Count, userId, selectedYear);

        return new GetTaxReturnsByYearResult
        {
            Year = selectedYear,
            TaxProfiles = taxProfiles.OrderByDescending(x => x.TaxYear).ToList(),
            TotalProfiles = taxProfiles.Count
        };
    }

    private string GetServiceTypeKey(ServiceType serviceType, Guid fmtClassId)
    {
        return serviceType switch
        {
            ServiceType.TaxReturns => $"TaxReturns_{fmtClassId}",
            ServiceType.TIN => "TIN",
            ServiceType.CAC => "CAC",
            ServiceType.NIN => "NIN",
            _ => serviceType.ToString()
        };
    }

    private string GetServiceTypeDisplayName(ServiceType serviceType, string className)
    {
        if (serviceType == ServiceType.TaxReturns && !string.IsNullOrEmpty(className))
        {
            return className.Contains("Individual", StringComparison.OrdinalIgnoreCase)
                ? "Personal Income Tax (Individuals / Sole Proprietors)"
                : className.Contains("Business", StringComparison.OrdinalIgnoreCase)
                    ? "Personal Income Tax (Small Businesses)"
                    : className.Contains("Corporate", StringComparison.OrdinalIgnoreCase)
                        ? "Corporate Income Tax"
                        : className;
        }

        return serviceType.ToString();
    }

    private async Task<decimal> GetSubscriptionBalanceAsync(Guid subscriptionId)
    {
        var unpaidBillings = await _subscriptionBillingRepository.GetUnpaidBillingsAsync(subscriptionId);
        return unpaidBillings.Sum(x => x.BalanceRemaining);
    }
}
