using Domain.Enums;

namespace Application.DTOs.TaxReturn;

public class FMTTaxReturnDetailResponse
{
    public string ProfileType { get; set; }
    public FMTTaxProfileDetailResult Profile { get; set; }
    public FMTProfileDataAddressResult? Address { get; set; }
    public FMTBookkeepingSummary BookkeepingSummary { get; set; }
    public List<FMTBookkeepingResult> IncomeEntries { get; set; } = new();
    public List<FMTBookkeepingResult> ExpenseEntries { get; set; } = new();
    public List<FMTBankStatementResult> BankStatements { get; set; } = new();
}

public class FMTTaxProfileDetailResult
{
    public Guid Id { get; set; }
    public Guid SubscriptionId { get; set; }
    public string InternalReferenceNo { get; set; }
    public string? FIRSReferenceNo { get; set; }
    public string? SIRSReferenceNo { get; set; }
    public string ClientName { get; set; }
    public string ClientEmail { get; set; }
    public string ClientPhoneNumber{ get; set; }
    public string TaxCategoryName { get; set; }
    public string PlanType { get; set; }
    public string SubscriptionStatus { get; set; }
    public string TaxFilingStatus { get; set; }
    public string ClearedForTaxFiling { get; set; }
    public int TaxYear { get; set; }
    public DateTime TaxFilingDeadline { get; set; }
    public bool IsFreeTrial { get; set; }
    public string FmtClass { get; set; }
    public string? BusinessName { get; set; }
    public DateTime ActivatedOn { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public bool IsAssigned { get; set; }
    public string? AssignedTo { get; set; }
    public string? LastUpdatedBy { get; set; }
    public string VATRegistrationStatus { get; set; }
}

public class FMTProfileDataAddressResult
{
    public string? NIN { get; set; }
    public string? TIN { get; set; }
    public string? CACRegistrationNo { get; set; }
    public string Address { get; set; }
    public string City { get; set; }
    public string State { get; set; }
    public string Country { get; set; }
    public string? ZipCode { get; set; }
}

public class FMTBookkeepingSummary
{
    public int TotalInflowCount { get; set; }
    public int TotalExpenseCount { get; set; }
    public decimal TotalInflowAmount { get; set; }
    public decimal TotalExpenseAmount { get; set; }
    public decimal TotalDeductibleAmount { get; set; }
}

public class FMTBookkeepingResult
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
    public string BookkeepingEntryStatus { get; set; } // do not include Draft entries
    public bool IsFileUploaded { get; set; }
    public string? FileUrl { get; set; }
    public int? NumberOfItems { get; set; }
    public List<FMTBookkeepingItemResult>? Items { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}

public class FMTBookkeepingItemResult
{
    //public int SN { get; set; }
    public Guid Id { get; set; }
    public string? ItemName { get; set; }
    public decimal Amount { get; set; }
    public decimal AmountInNaira { get; set; }
    public bool? IsDeductible { get; set; }
}

public class FMTBankStatementResult
{
    public Guid Id { get; set; }
    public string FileName { get; set; }
    public string? FileUrl { get; set; }
    public string BankName { get; set; }
    public string? AccountNumber { get; set; }
    public string Month { get; set; }
    public int Year { get; set; }
    public DateTime DateUploaded { get; set; }
}
