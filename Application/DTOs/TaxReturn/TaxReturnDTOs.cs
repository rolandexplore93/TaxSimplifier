using Domain.Enums;

namespace Application.DTOs.TaxReturn;

public class GetTaxReturnsSummaryResult
{
    public List<TaxReturnYearGroup> TaxReturnsByYear { get; set; } = new();
    public int TotalProfiles { get; set; }
}

public class TaxReturnYearGroup
{
    public int TaxYear { get; set; }
    public List<TaxProfileSummary> TaxProfiles { get; set; } = new();
}

public class TaxProfileSummary
{
    public Guid TaxFilingCaseId { get; set; }
    public string InternalReferenceNo { get; set; }
    public string TaxCategoryName { get; set; }
    public string ProfileType { get; set; }
    public string? NIN { get; set; }
    public string? TIN { get; set; }
    public string? CACRegistrationNo { get; set; }
    public ProfileDataAddressResult? Address { get; set; }
    public string PlanType { get; set; }
    public string SubscriptionStatus { get; set; }
    public decimal SubscriptionBalance { get; set; }
    public string TaxFilingStatus { get; set; }
    public DateTime? ActivatedOn { get; set; }
    public DateTime? NextPaymentDueDate { get; set; }
    public string FMTClassName { get; set; }
}

public class GetTaxReturnDetailResult
{
    public TaxProfileDetailResult Profile { get; set; }
    public string ProfileType { get; set; }
    public string? NIN { get; set; }
    public string? TIN { get; set; }
    public string? CACRegistrationNo { get; set; }
    public ProfileDataAddressResult? Address { get; set; }
    public BookkeepingSummary BookkeepingSummary { get; set; }
    public List<BookkeepingResult> IncomeEntries { get; set; } = new();
    public List<BookkeepingResult> ExpenseEntries { get; set; } = new();
    public List<BankStatementResult> BankStatements { get; set; } = new();
    public FeatureLimitResult FeatureLimits { get; set; }
}

public class ProfileDataAddressResult
{
    public string Address { get; set; }
    public string City { get; set; }
    public string State { get; set; }
    public string Country { get; set; }
    public string? ZipCode { get; set; }
}

public class TaxProfileDetailResult
{
    public Guid Id { get; set; }
    public Guid SubscriptionId { get; set; }
    public string InternalReferenceNo { get; set; }
    public string ServiceType { get; set; }
    public string TaxCategoryName { get; set; }
    public string PlanType { get; set; }
    public string SubscriptionStatus { get; set; }
    public string TaxFilingStatus { get; set; }
    public string ClearedForTaxFiling { get; set; }
    public int TaxYear { get; set; }
    public bool IsFreeTrial { get; set; }
    public string FmtClass { get; set; }
    public string? BusinessName { get; set; }
    public DateTime ActivatedOn { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public bool IsAssigned { get; set; }
    // Billing fields
    public decimal PlanCost { get; set; }
    public decimal AmountPaid { get; set; }
    public decimal BalanceRemaining { get; set; }
    public decimal AmountDue { get; set; }
    public DateTime? NextPaymentDueDate { get; set; }
    public string BillingStatus { get; set; }
    public string VATRegistrationStatus { get; set; }
}

public class BookkeepingSummary
{
    public int TotalInflowCount { get; set; }
    public int TotalExpenseCount { get; set; }
    public decimal TotalInflowAmount { get; set; }
    public decimal TotalExpenseAmount { get; set; }
    public decimal TotalDeductibleAmount { get; set; }
    public decimal NetAmount { get; set; }
}

public class BookkeepingResult
{
    public Guid Id { get; set; }
    public BookkeepingType BookkeepingType { get; set; }
    public EntryMethod EntryMethod { get; set; }
    public string Category { get; set; }
    public string? Description { get; set; }
    public string Currency { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? ConversionRate { get; set; }
    public decimal? SubtotalAmountNaira { get; set; }
    public decimal? VATAmountNaira { get; set; }
    public decimal? TotalAmountNaira { get; set; }
    public DateTime TransactionDate { get; set; }
    public string? SourceOfIncome { get; set; }
    public string? CountryOfIncomeSource { get; set; }
    public bool? HasDeductibleItems { get; set; }
    public bool? IsReconciled { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Vendor { get; set; }
    public string BookkeepingEntryStatus { get; set; } = "Draft";
    public bool IsFileUploaded { get; set; }
    public string? FileUrl { get; set; }
    public int? NumberOfItems { get; set; }
    public List<BookkeepingItemResult>? Items { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}

public class BookkeepingItemResult
{
    //public int SN { get; set; }
    public Guid Id { get; set; }
    public string? ItemName { get; set; }
    public decimal Amount { get; set; }
    public decimal AmountInNaira { get; set; }
    public bool? IsDeductible { get; set; }
}

public class BankStatementResult
{
    public Guid Id { get; set; }
    public string FileName { get; set; }
    public string? FileUrl { get; set; }
    public string BankName { get; set; }
    public string? AccountNumber { get; set; }
    public string Month { get; set; }
    public int Year { get; set; }
    public bool? IsReconciled { get; set; }
    public DateTime DateUploaded { get; set; }
}

public class FeatureLimitResult
{
    public int? MaxBookkeepingEntries { get; set; }
    public int? MaxAIAssistedEntries { get; set; }
    public int? MaxBankStatements { get; set; }
    public int CurrentBookkeepingCount { get; set; }
    public int CurrentAIAssistedCount { get; set; }
    public int CurrentBankStatementCount { get; set; }
    public bool CanAddBookkeeping { get; set; }
    public bool CanAddAIAssistedBookkeeping { get; set; }
    public bool CanUploadBankStatement { get; set; }
}
