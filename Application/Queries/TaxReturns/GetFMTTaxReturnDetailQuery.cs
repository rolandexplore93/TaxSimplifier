using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetFMTTaxReturnDetailQuery : IRequest<FMTTaxReturnDetailResponse>
{
    [JsonIgnore]
    public Guid TaxFilingCaseId { get; set; }
}

public class GetFMTTaxReturnDetailQueryValidator : AbstractValidator<GetFMTTaxReturnDetailQuery>
{
    public GetFMTTaxReturnDetailQueryValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty()
            .WithMessage("Tax filing case ID is required");
    }
}

public class GetFMTTaxReturnDetailQueryHandler : IRequestHandler<GetFMTTaxReturnDetailQuery, FMTTaxReturnDetailResponse>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ITaxFilingProfileDataRepository _profileDataRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IBookkeepingItemRepository _bookkeepingItemRepository;
    private readonly IMediaRepository _mediaRepository;
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;

    public GetFMTTaxReturnDetailQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ISubscriptionRepository subscriptionRepository,
        IFMTClassRepository fmtClassRepository,
        ITaxFilingProfileDataRepository profileDataRepository,
        IBookkeepingRepository bookkeepingRepository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        IMediaRepository mediaRepository,
        IBankStatementRepository bankStatementRepository,
        IUserIdentityService userIdentityService,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _subscriptionRepository = subscriptionRepository;
        _fmtClassRepository = fmtClassRepository;
        _profileDataRepository = profileDataRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _bookkeepingItemRepository = bookkeepingItemRepository;
        _mediaRepository = mediaRepository;
        _bankStatementRepository = bankStatementRepository;
        _userIdentityService = userIdentityService;
        _currentUserService = currentUserService;
    }

    public async Task<FMTTaxReturnDetailResponse> Handle(GetFMTTaxReturnDetailQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var requesterId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetFMTTaxReturnDetail: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId)
            ?? throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"GetFMTTaxReturnDetail: TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);

        var subscription = await _subscriptionRepository.GetByIdAsync(taxFilingCase.SubscriptionId)
            ?? throw new DomainException(
                userMessage: UserMessages.SubscriptionNotFound,
                logMessage: $"GetFMTTaxReturnDetail: Subscription {taxFilingCase.SubscriptionId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);

        var fmtClass = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
        var owner = await _userIdentityService.GetUserByIdAsync(taxFilingCase.UserId);

        var assignedToName = string.Empty;
        if (taxFilingCase.AssignedTo.HasValue)
        {
            var assignedUser = await _userIdentityService.GetUserByIdAsync(taxFilingCase.AssignedTo.Value);
            if (assignedUser != null)
                assignedToName = $"{assignedUser.FirstName} {assignedUser.LastName}".Trim();
        }

        var lastUpdatedByName = string.Empty;
        if (taxFilingCase.LastUpdatedBy.HasValue)
        {
            var updatedBy = await _userIdentityService.GetUserByIdAsync(taxFilingCase.LastUpdatedBy.Value);
            if (updatedBy != null)
                lastUpdatedByName = $"{updatedBy.FirstName} {updatedBy.LastName}".Trim();
        }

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
        var bookkeepingEntries = await _bookkeepingRepository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);

        var incomeEntries = new List<FMTBookkeepingResult>();
        var expenseEntries = new List<FMTBookkeepingResult>();
        decimal totalDeductibleAmount = 0;

        foreach (var entry in bookkeepingEntries.Where(x => x.BookkeepingEntryStatus != BookkeepingEntryStatus.Draft))
        {
            var mapped = await MapBookkeepingAsync(entry, cancellationToken);
            if (entry.BookkeepingType == BookkeepingType.Inflow)
                incomeEntries.Add(mapped);
            else
            {
                expenseEntries.Add(mapped);
                if (mapped.Items != null)
                    totalDeductibleAmount += mapped.Items.Where(i => i.IsDeductible == true).Sum(i => i.AmountInNaira);
            }
        }

        var bankStatements = await _bankStatementRepository.GetByTaxFilingCaseIdAsync(request.TaxFilingCaseId);
        var bankStatementResults = bankStatements.Select(statement => new FMTBankStatementResult
        {
            Id = statement.Id,
            FileName = statement.FileName,
            FileUrl = $"/api/files/bank-statement/{statement.Id}",
            BankName = statement.BankName,
            AccountNumber = statement.AccountNumber,
            Month = statement.Month,
            Year = statement.Year,
            DateUploaded = statement.CreatedAt
        }).ToList();

        var summary = new FMTBookkeepingSummary
        {
            TotalInflowCount = incomeEntries.Count,
            TotalExpenseCount = expenseEntries.Count,
            TotalInflowAmount = incomeEntries.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate)),
            TotalExpenseAmount = expenseEntries.Sum(x => DomainUtil.ResolveAmountInNaira(x.TotalAmountNaira, x.TotalAmount, x.ConversionRate)),
            TotalDeductibleAmount = totalDeductibleAmount
        };

        var dueDate = new DateTime(taxFilingCase.TaxYear + 1, 3, 31);
        var response = new FMTTaxReturnDetailResponse
        {
            Profile = new FMTTaxProfileDetailResult
            {
                Id = taxFilingCase.Id,
                SubscriptionId = subscription.Id,
                InternalReferenceNo = taxFilingCase.InternalReferenceNo,
                FIRSReferenceNo = taxFilingCase.FirsReferenceNo,
                SIRSReferenceNo = taxFilingCase.SirsReferenceNo,
                ClientName = owner != null ? $"{owner.FirstName} {owner.LastName}".Trim() : "Unknown",
                ClientEmail = owner?.Email ?? string.Empty,
                ClientPhoneNumber = owner?.PhoneNumber ?? string.Empty,
                TaxCategoryName = fmtClass?.TaxCategoryName ?? "Unknown",
                PlanType = DisplayNameHelper.GetPlanTypeDisplayName(subscription.PlanType),
                SubscriptionStatus = DisplayNameHelper.GetSubscriptionStatusDisplayName(subscription.SubscriptionStatus),
                TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(taxFilingCase.TaxFilingStatus),
                ClearedForTaxFiling = DisplayNameHelper.GetClearedForTaxFilingDisplayName(taxFilingCase.ClearedForTaxFiling),
                TaxYear = taxFilingCase.TaxYear,
                TaxFilingDeadline = dueDate,
                IsFreeTrial = subscription.PlanType == PlanType.FreeTrial,
                FmtClass = fmtClass?.ClassName ?? "N/A",
                BusinessName = taxFilingCase.BusinessName,
                ActivatedOn = taxFilingCase.CreatedAt,
                ModifiedAt = taxFilingCase.UpdatedAt,
                IsAssigned = taxFilingCase.AssignedTo.HasValue,
                AssignedTo = string.IsNullOrWhiteSpace(assignedToName) ? null : assignedToName,
                LastUpdatedBy = string.IsNullOrWhiteSpace(lastUpdatedByName) ? null : lastUpdatedByName,
                VATRegistrationStatus = DisplayNameHelper.GetVATRegistrationStatusDisplayName(taxFilingCase.VATRegistrationStatus)
            },
            ProfileType = profileType,
            BookkeepingSummary = summary,
            IncomeEntries = incomeEntries,
            ExpenseEntries = expenseEntries,
            BankStatements = bankStatementResults
        };

        if (profileData != null)
        {
            response.Address = new FMTProfileDataAddressResult
            {
                NIN = profileData.NIN,
                TIN = profileData.TIN,
                CACRegistrationNo = profileData.CACRegistrationNo,
                Address = profileData.Address ?? string.Empty,
                City = profileData.City ?? string.Empty,
                State = profileData.State ?? string.Empty,
                Country = profileData.Country ?? string.Empty,
                ZipCode = profileData.ZipCode
            };
        }

        return response;
    }

    private async Task<FMTBookkeepingResult> MapBookkeepingAsync(Domain.Entities.Bookkeeping entry, CancellationToken cancellationToken)
    {
        List<FMTBookkeepingItemResult>? items = null;
        if (entry.BookkeepingType == BookkeepingType.Expense)
        {
            var bookkeepingItems = await _bookkeepingItemRepository.GetByBookkeepingIdAsync(entry.Id, cancellationToken);
            if (bookkeepingItems.Any())
            {
                var rate = entry.ConversionRate ?? 1m;
                items = bookkeepingItems.Select((i, index) => new FMTBookkeepingItemResult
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

        string? fileUrl = null;
        if (entry.IsFileUploaded)
        {
            var media = await _mediaRepository.FirstOrDefaultAsync(m => m.BookkeepingId == entry.Id, cancellationToken);
            if (media != null)
                fileUrl = $"/api/files/media/{media.Id}";
        }

        return new FMTBookkeepingResult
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
            PaymentMethod = entry.PaymentMethod?.ToString(),
            Vendor = entry.Vendor,
            BookkeepingEntryStatus = entry.BookkeepingEntryStatus.ToString(),
            IsFileUploaded = entry.IsFileUploaded,
            FileUrl = fileUrl,
            NumberOfItems = entry.NumberOfItems,
            Items = items,
            CreatedAt = entry.CreatedAt,
            ModifiedAt = entry.ModifiedAt
        };
    }

}
