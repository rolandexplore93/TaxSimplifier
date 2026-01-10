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
using System.Text.Json.Serialization;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetTaxReturnDetailQuery : IRequest<GetTaxReturnDetailResult>
{
    [JsonIgnore]
    public Guid TaxFilingCaseId { get; set; }
}

public class GetTaxReturnDetailQueryValidator : AbstractValidator<GetTaxReturnDetailQuery>
{
    public GetTaxReturnDetailQueryValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty()
            .WithMessage("Tax filing case ID is required");
    }
}

public class GetTaxReturnDetailQueryHandler : IRequestHandler<GetTaxReturnDetailQuery, GetTaxReturnDetailResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public GetTaxReturnDetailQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ISubscriptionRepository subscriptionRepository,
        IFMTClassRepository fmtClassRepository,
        IBookkeepingRepository bookkeepingRepository,
        IBankStatementRepository bankStatementRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _subscriptionRepository = subscriptionRepository;
        _fmtClassRepository = fmtClassRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _bankStatementRepository = bankStatementRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetTaxReturnDetailResult> Handle(GetTaxReturnDetailQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "GetTaxReturnDetail: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: "Tax filing case not found",
                logMessage: $"TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: "TAX_FILING_CASE_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to tax filing case",
                logMessage: $"User {userId} attempted to access TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var subscription = await _subscriptionRepository.GetByIdAsync(taxFilingCase.SubscriptionId);
        if (subscription == null)
        {
            throw new DomainException(
                userMessage: "Subscription not found",
                logMessage: $"Subscription {taxFilingCase.SubscriptionId} not found",
                errorCode: "SUBSCRIPTION_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);

        var bookkeepingEntries = await _bookkeepingRepository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);

        var incomeEntries = bookkeepingEntries
            .Where(x => x.BookkeepingType == BookkeepingType.Inflow)
            .Select(MapToBookkeepingEntryResult)
            .ToList();

        var expenseEntries = bookkeepingEntries
            .Where(x => x.BookkeepingType == BookkeepingType.Expense)
            .Select(MapToBookkeepingEntryResult)
            .ToList();

        var bankStatements = await _bankStatementRepository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);

        var summary = new BookkeepingSummaryResult
        {
            TotalIncomeEntries = incomeEntries.Count,
            TotalExpenseEntries = expenseEntries.Count,
            TotalIncomeAmount = incomeEntries.Sum(x => x.TotalAmount),
            TotalExpenseAmount = expenseEntries.Sum(x => x.TotalAmount),
            NetIncome = incomeEntries.Sum(x => x.TotalAmount) - expenseEntries.Sum(x => x.TotalAmount),
            IncomeEntriesWithoutReceipts = incomeEntries.Count(x => !x.IsFileUploaded),
            ExpenseEntriesWithoutReceipts = expenseEntries.Count(x => !x.IsFileUploaded),
            HasMissingDocuments = bookkeepingEntries.Any(x => !x.IsFileUploaded)
        };

        var featureLimits = await GetFeatureLimitsAsync(subscription.Id, summary);

        _logger.LogInfo("Retrieved tax return detail for TaxFilingCase {TaxFilingCaseId}", request.TaxFilingCaseId);

        return new GetTaxReturnDetailResult
        {
            Profile = new TaxProfileDetailResult
            {
                Id = taxFilingCase.Id,
                ReferenceNumber = taxFilingCase.InternalReferenceNo,
                Type = subscription.ServiceType.ToString(),
                TypeDisplayName = fmtClass?.ClassName ?? subscription.ServiceType.ToString(),
                SubscriptionStatus = subscription.SubscriptionStatus.ToString(),
                TaxFilingStatus = taxFilingCase.TaxFilingStatus.ToString(),
                TaxYear = subscription.TaxYear,
                IsFreeTrial = subscription.PlanType == PlanType.FreeTrial,
                FmtClass = fmtClass?.ClassName ?? "N/A",
                CreatedAt = taxFilingCase.CreatedAt,
                ModifiedAt = taxFilingCase.UpdatedAt
            },
            BookkeepingSummary = summary,
            IncomeEntries = incomeEntries,
            ExpenseEntries = expenseEntries,
            BankStatements = bankStatements.Select(MapToBankStatementResult).ToList(),
            FeatureLimits = featureLimits
        };
    }

    private BookkeepingEntryResult MapToBookkeepingEntryResult(Domain.Entities.Bookkeeping entry)
    {
        return new BookkeepingEntryResult
        {
            Id = entry.Id,
            Category = entry.Category,
            Description = entry.Description,
            SubtotalAmount = entry.SubtotalAmount,
            VATAmount = entry.VATAmount,
            TotalAmount = entry.TotalAmount,
            TransactionDate = entry.TransactionDate,
            IsFileUploaded = entry.IsFileUploaded,
            HasDeductibleItems = entry.HasDeductibleItems,
            IsReconciled = entry.IsReconciled,
            SourceOfIncome = entry.SourceOfIncome,
            CountryOfIncomeSource = entry.CountryOfIncomeSource,
            CreatedAt = entry.CreatedAt
        };
    }

    private BankStatementResult MapToBankStatementResult(Domain.Entities.BankStatement statement)
    {
        return new BankStatementResult
        {
            Id = statement.Id,
            Month = statement.Month,
            Year = statement.Year,
            MonthName = GetMonthName(statement.Month),
            BankName = statement.BankName,
            AccountNumberLast4 = statement.AccountNumberLast4,
            FileUrl = statement.FileUrl,
            IsReconciled = statement.IsReconciled,
            CreatedAt = statement.CreatedAt
        };
    }

    private string GetMonthName(int month)
    {
        return month switch
        {
            1 => "January",
            2 => "February",
            3 => "March",
            4 => "April",
            5 => "May",
            6 => "June",
            7 => "July",
            8 => "August",
            9 => "September",
            10 => "October",
            11 => "November",
            12 => "December",
            _ => "Unknown"
        };
    }

    private async Task<FeatureLimitResult> GetFeatureLimitsAsync(
        Guid subscriptionId,
        BookkeepingSummaryResult summary)
    {
        var entitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(
            subscriptionId,
            FeatureKey.DocumentUpload);

        if (entitlement == null || !entitlement.IsEnabled)
        {
            return new FeatureLimitResult
            {
                IsFreeTrial = false,
                MaxIncomeEntries = null,
                MaxExpenseEntries = null,
                CurrentIncomeCount = summary.TotalIncomeEntries,
                CurrentExpenseCount = summary.TotalExpenseEntries,
                CanAddIncome = false,
                CanAddExpense = false,
                Message = "Bookkeeping feature not available on your current plan"
            };
        }

        if (!entitlement.UsageLimit.HasValue)
        {
            return new FeatureLimitResult
            {
                IsFreeTrial = false,
                MaxIncomeEntries = null,
                MaxExpenseEntries = null,
                CurrentIncomeCount = summary.TotalIncomeEntries,
                CurrentExpenseCount = summary.TotalExpenseEntries,
                CanAddIncome = true,
                CanAddExpense = true,
                Message = "Unlimited bookkeeping entries"
            };
        }

        var limitPerType = entitlement.UsageLimit.Value / 2;

        return new FeatureLimitResult
        {
            IsFreeTrial = true,
            MaxIncomeEntries = limitPerType,
            MaxExpenseEntries = limitPerType,
            CurrentIncomeCount = summary.TotalIncomeEntries,
            CurrentExpenseCount = summary.TotalExpenseEntries,
            CanAddIncome = summary.TotalIncomeEntries < limitPerType,
            CanAddExpense = summary.TotalExpenseEntries < limitPerType,
            Message = $"Free trial: {limitPerType} income + {limitPerType} expense entries"
        };
    }
}
