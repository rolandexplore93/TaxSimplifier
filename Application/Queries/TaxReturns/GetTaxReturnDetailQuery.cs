using Application.Common.Logging;
using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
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
    private readonly ISubscriptionBillingRepository _subscriptionBillingRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ITaxFilingProfileDataRepository _profileDataRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IBookkeepingItemRepository _bookkeepingItemRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public GetTaxReturnDetailQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ISubscriptionRepository subscriptionRepository,
        ISubscriptionBillingRepository subscriptionBillingRepository,
        IFMTClassRepository fmtClassRepository,
        ITaxFilingProfileDataRepository profileDataRepository,
        IBookkeepingRepository bookkeepingRepository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        IMediaRepository mediaRepository,
        IBankStatementRepository bankStatementRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _subscriptionRepository = subscriptionRepository;
        _subscriptionBillingRepository = subscriptionBillingRepository;
        _fmtClassRepository = fmtClassRepository;
        _profileDataRepository = profileDataRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _bookkeepingItemRepository = bookkeepingItemRepository;
        _mediaRepository = mediaRepository;
        _bankStatementRepository = bankStatementRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetTaxReturnDetailResult> Handle(GetTaxReturnDetailQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTaxReturnDetail: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} attempted to access TaxFilingCase {request.TaxFilingCaseId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        var subscription = await _subscriptionRepository.GetByIdAsync(taxFilingCase.SubscriptionId);
        if (subscription == null)
        {
            throw new DomainException(
                userMessage: UserMessages.SubscriptionNotFound,
                logMessage: $"Subscription {taxFilingCase.SubscriptionId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        var billing = await _subscriptionBillingRepository.GetBySubscriptionIdAsync(subscription.Id);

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

        var profileData = await _profileDataRepository.FirstOrDefaultAsync(p => p.TaxFilingCaseId == request.TaxFilingCaseId, cancellationToken);
        var isIndividual = categoryGroup == TaxCategoryName.PIT_Individuals;
        ValidateProfileDataComplete(profileData, isIndividual);

        var bookkeepingEntries = await _bookkeepingRepository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);

        var incomeEntries = new List<BookkeepingResult>();
        var expenseEntries = new List<BookkeepingResult>();
        decimal totalDeductibleAmount = 0;

        foreach (var entry in bookkeepingEntries)
        {
            var bookkeepingResult = await MapToBookkeepingResultAsync(entry, cancellationToken);

            if (entry.BookkeepingType == BookkeepingType.Inflow)
            {
                incomeEntries.Add(bookkeepingResult);
            }
            else
            {
                expenseEntries.Add(bookkeepingResult);

                // Calculate deductible amount from items
                if (bookkeepingResult.Items != null)
                {
                    totalDeductibleAmount += bookkeepingResult.Items
                        .Where(i => i.IsDeductible == true)
                        .Sum(i => i.AmountInNaira);
                }
            }
        }

        var bankStatements = await _bankStatementRepository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);
        var bankStatementResults = new List<BankStatementResult>();
        foreach (var statement in bankStatements)
        {
            bankStatementResults.Add(new BankStatementResult
            {
                Id = statement.Id,
                FileName = statement.FileName,
                FileUrl = $"/api/files/bank-statement/{statement.Id}",
                BankName = statement.BankName,
                AccountNumber = statement.AccountNumber,
                Month = statement.Month,
                Year = statement.Year,
                IsReconciled = statement.IsReconciled,
                DateUploaded = statement.CreatedAt
            });
        }

        var summary = new BookkeepingSummary
        {
            TotalInflowCount = incomeEntries.Count,
            TotalExpenseCount = expenseEntries.Count,
            TotalInflowAmount = incomeEntries.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate)),
            TotalExpenseAmount = expenseEntries.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate)),
            TotalDeductibleAmount = totalDeductibleAmount,
            NetAmount = incomeEntries.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate))
                - expenseEntries.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate))
        };

        var featureLimits = await GetFeatureLimitsAsync(subscription.Id, request.TaxFilingCaseId, bankStatementResults.Count);

        _logger.LogInfo("Retrieved tax return detail for TaxFilingCase {TaxFilingCaseId}", request.TaxFilingCaseId);

        var result = new GetTaxReturnDetailResult
        {
            Profile = new TaxProfileDetailResult
            {
                Id = taxFilingCase.Id,
                SubscriptionId = subscription.Id,
                InternalReferenceNo = taxFilingCase.InternalReferenceNo,
                ServiceType = subscription.ServiceType.ToString(),
                TaxCategoryName = fmtClass?.TaxCategoryName ?? subscription.ServiceType.ToString(),
                PlanType = DisplayNameHelper.GetPlanTypeDisplayName(subscription.PlanType),
                SubscriptionStatus = DisplayNameHelper.GetSubscriptionStatusDisplayName(subscription.SubscriptionStatus),
                TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(taxFilingCase.TaxFilingStatus),
                ClearedForTaxFiling = DisplayNameHelper.GetClearedForTaxFilingDisplayName(taxFilingCase.ClearedForTaxFiling),
                TaxYear = subscription.TaxYear,
                IsFreeTrial = subscription.PlanType == PlanType.FreeTrial,
                FmtClass = fmtClass?.ClassName ?? "N/A",
                BusinessName = taxFilingCase.BusinessName,
                ActivatedOn = taxFilingCase.CreatedAt,
                ModifiedAt = taxFilingCase.UpdatedAt,
                IsAssigned = taxFilingCase.AssignedTo.HasValue,
                PlanCost = billing?.Price ?? 0,
                AmountPaid = billing?.AmountPaid ?? 0,
                BalanceRemaining = billing?.BalanceRemaining ?? 0,
                AmountDue = billing != null ? DomainUtil.CalculateNextInstallmentAmount(billing.Price, billing.BalanceRemaining, subscription.PlanType) : 0,
                NextPaymentDueDate = billing?.NextPaymentDueAt,
                BillingStatus = DisplayNameHelper.GetBillingStatusDisplayName(billing?.BillingStatus ?? BillingStatus.None),
                VATRegistrationStatus = DisplayNameHelper.GetVATRegistrationStatusDisplayName(taxFilingCase.VATRegistrationStatus)
            },
            ProfileType = profileType,
            NIN = profileData?.NIN,
            TIN = profileData?.TIN,
            CACRegistrationNo = profileData?.CACRegistrationNo,
            BookkeepingSummary = summary,
            IncomeEntries = incomeEntries,
            ExpenseEntries = expenseEntries,
            BankStatements = bankStatementResults,
            FeatureLimits = featureLimits
        };

        if (profileData != null && !string.IsNullOrWhiteSpace(profileData.Address))
        {
            result.Address = new ProfileDataAddressResult
            {
                Address = profileData.Address,
                City = profileData.City!,
                State = profileData.State!,
                Country = profileData.Country!,
                ZipCode = profileData.ZipCode
            };
        }

        return result;
    }

    private async Task<BookkeepingResult> MapToBookkeepingResultAsync(Domain.Entities.Bookkeeping entry, CancellationToken cancellationToken)
    {
        // Get items for expense type
        List<BookkeepingItemResult>? items = null;
        if (entry.BookkeepingType == BookkeepingType.Expense)
        {
            var bookkeepingItems = await _bookkeepingItemRepository.GetByBookkeepingIdAsync(entry.Id, cancellationToken);
            if (bookkeepingItems.Any())
            {
                var rate = entry.ConversionRate ?? 1m;
                items = bookkeepingItems.Select((i, index) => new BookkeepingItemResult
                {
                    //SN = index + 1,
                    Id = i.Id,
                    ItemName = i.ItemName,
                    Amount = i.Amount,
                    AmountInNaira = i.Amount * rate,
                    IsDeductible = i.IsDeductible
                }).ToList();
            }
        }

        // Get proxy download URL if file uploaded
        string? fileUrl = null;
        if (entry.IsFileUploaded)
        {
            var media = await _mediaRepository.FirstOrDefaultAsync(m => m.BookkeepingId == entry.Id, cancellationToken);
            if (media != null)
            {
                fileUrl = $"/api/files/media/{media.Id}";
            }
        }

        return new BookkeepingResult
        {
            Id = entry.Id,
            BookkeepingType = entry.BookkeepingType,
            EntryMethod = entry.EntryMethod,
            Category = entry.Category,
            Description = entry.Description,
            Currency = entry.Currency,
            SubtotalAmount = entry.SubtotalAmount,
            VATAmount = entry.VATAmount,
            TotalAmount = entry.TotalAmount,
            ConversionRate = entry.ConversionRate,
            SubtotalAmountNaira = entry.SubtotalAmountNaira,
            VATAmountNaira = entry.VATAmountNaira,
            TotalAmountNaira = entry.TotalAmountNaira,
            TransactionDate = entry.TransactionDate,
            SourceOfIncome = entry.SourceOfIncome,
            CountryOfIncomeSource = entry.CountryOfIncomeSource,
            HasDeductibleItems = entry.HasDeductibleItems,
            IsReconciled = entry.IsReconciled,
            IsFileUploaded = entry.IsFileUploaded,
            FileUrl = fileUrl,
            NumberOfItems = entry.NumberOfItems,
            Items = items,
            PaymentMethod = entry.PaymentMethod?.ToString(),
            Vendor = entry.Vendor,
            BookkeepingEntryStatus = entry.BookkeepingEntryStatus.ToString(),
            CreatedAt = entry.CreatedAt,
            ModifiedAt = entry.ModifiedAt
        };
    }

    private async Task<FeatureLimitResult> GetFeatureLimitsAsync(Guid subscriptionId, Guid taxFilingCaseId, int bankStatementCount)
    {
        var counts = await _bookkeepingRepository.GetBookkeepingCountsAsync(taxFilingCaseId);

        var bookkeepingEntitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(
            subscriptionId, FeatureKey.BookkeepingUpload);

        var aiEntitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(subscriptionId, FeatureKey.AIAssistedBookkeepingUpload);

        var bankStatementEntitlement = await _featureEntitlementRepository.GetBySubscriptionAndFeatureAsync(
            subscriptionId, FeatureKey.BankStatementUpload);

        var canUploadBankStatement = bankStatementEntitlement is { IsEnabled: true }
            && (!bankStatementEntitlement.UsageLimit.HasValue || bankStatementCount < bankStatementEntitlement.UsageLimit.Value);

        var maxBookkeeping = bookkeepingEntitlement is { IsEnabled: true } ? bookkeepingEntitlement.UsageLimit : 0;
        var maxAI = aiEntitlement is { IsEnabled: true } ? aiEntitlement.UsageLimit : 0;

        var canAddBookkeeping = bookkeepingEntitlement is { IsEnabled: true }
            && (!maxBookkeeping.HasValue || counts.TotalCount < maxBookkeeping.Value);

        var canAddAI = canAddBookkeeping
            && aiEntitlement is { IsEnabled: true }
            && (!maxAI.HasValue || counts.AIAssistedCount < maxAI.Value);

        return new FeatureLimitResult
        {
            MaxBookkeepingEntries = maxBookkeeping,
            MaxAIAssistedEntries = maxAI,
            MaxBankStatements = bankStatementEntitlement is { IsEnabled: true } ? bankStatementEntitlement.UsageLimit : 0,
            CurrentBookkeepingCount = counts.TotalCount,
            CurrentAIAssistedCount = counts.AIAssistedCount,
            CurrentBankStatementCount = bankStatementCount,
            CanAddBookkeeping = canAddBookkeeping,
            CanAddAIAssistedBookkeeping = canAddAI,
            CanUploadBankStatement = canUploadBankStatement
        };
    }

    private static void ValidateProfileDataComplete(Domain.Entities.TaxFilingProfileData? profileData, bool isIndividual)
    {
        if (profileData == null)
        {
            var firstStep = isIndividual ? "NIN" : "CAC Registration Number";
            throw new DomainException(
                userMessage: $"Please complete your tax profile before viewing tax return details. Start by providing your {firstStep}.",
                logMessage: "GetTaxReturnDetail: Profile data not found",
                errorCode: ErrorCodes.PrerequisiteNotMet,
                statusCode: StatusCodes.BadRequest);
        }
        if (isIndividual && string.IsNullOrWhiteSpace(profileData.NIN))
        {
            throw new DomainException(
                userMessage: "NIN is required for tax filing. Please provide your NIN.",
                logMessage: "GetTaxReturnDetail: NIN not provided",
                errorCode: ErrorCodes.PrerequisiteNotMet,
                statusCode: StatusCodes.BadRequest);
        }
        if (!isIndividual && string.IsNullOrWhiteSpace(profileData.CACRegistrationNo))
        {
            throw new DomainException(
                userMessage: "CAC Registration Number is required for business tax filing. Please provide your CAC Registration Number.",
                logMessage: "GetTaxReturnDetail: CAC Registration Number not provided",
                errorCode: ErrorCodes.PrerequisiteNotMet,
                statusCode: StatusCodes.BadRequest);
        }
        if (string.IsNullOrWhiteSpace(profileData.TIN))
        {
            throw new DomainException(
                userMessage: "TIN is required for tax filing. Please provide your TIN.",
                logMessage: "GetTaxReturnDetail: TIN not provided",
                errorCode: ErrorCodes.PrerequisiteNotMet,
                statusCode: StatusCodes.BadRequest);
        }
        if (string.IsNullOrWhiteSpace(profileData.Address))
        {
            throw new DomainException(
                userMessage: "Address is required to determine if to file your tax at state or federal level. Please provide your address below.",
                logMessage: "GetTaxReturnDetail: Address not provided",
                errorCode: ErrorCodes.PrerequisiteNotMet,
                statusCode: StatusCodes.BadRequest);
        }
    }
}
