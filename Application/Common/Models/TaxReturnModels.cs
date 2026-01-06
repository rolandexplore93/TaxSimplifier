namespace Application.Common.Models;

public class TaxProfileCardResult
{
    public Guid Id { get; set; }
    public string ReferenceNumber { get; set; }
    public string Type { get; set; }
    public string TypeDisplayName { get; set; }
    public string SubscriptionStatus { get; set; }
    public decimal SubscriptionBalance { get; set; }
    public string TaxFilingStatus { get; set; }
    public DateTime? NextPaymentDue { get; set; }
    public string FmtClass { get; set; }
    public int TaxYear { get; set; }
    public bool IsFreeTrial { get; set; }
    public bool CanEdit { get; set; }
    public bool HasMissingDocuments { get; set; }
    public int TotalBookkeepingEntries { get; set; }
    public int EntriesWithoutReceipts { get; set; }
}

public class GetTaxReturnsByYearResult
{
    public int Year { get; set; }
    public List<TaxProfileCardResult> TaxProfiles { get; set; } = new();
    public int TotalProfiles { get; set; }
}

public class GetTaxReturnDetailResult
{
    public TaxProfileDetailResult Profile { get; set; }
    public BookkeepingSummaryResult BookkeepingSummary { get; set; }
    public List<BookkeepingEntryResult> IncomeEntries { get; set; } = new();
    public List<BookkeepingEntryResult> ExpenseEntries { get; set; } = new();
    public List<BankStatementResult> BankStatements { get; set; } = new();
    public FeatureLimitResult FeatureLimits { get; set; }
}

public class TaxProfileDetailResult
{
    public Guid Id { get; set; }
    public string ReferenceNumber { get; set; }
    public string Type { get; set; }
    public string TypeDisplayName { get; set; }
    public string SubscriptionStatus { get; set; }
    public string TaxFilingStatus { get; set; }
    public int TaxYear { get; set; }
    public bool IsFreeTrial { get; set; }
    public string FmtClass { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}

public class BookkeepingSummaryResult
{
    public int TotalIncomeEntries { get; set; }
    public int TotalExpenseEntries { get; set; }
    public decimal TotalIncomeAmount { get; set; }
    public decimal TotalExpenseAmount { get; set; }
    public decimal NetIncome { get; set; }
    public int IncomeEntriesWithoutReceipts { get; set; }
    public int ExpenseEntriesWithoutReceipts { get; set; }
    public bool HasMissingDocuments { get; set; }
}

public class BookkeepingEntryResult
{
    public Guid Id { get; set; }
    public string Category { get; set; }
    public string Description { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime TransactionDate { get; set; }
    public bool IsFileUploaded { get; set; }
    public bool? IsDeductible { get; set; }
    public bool? IsReconciled { get; set; }
    public string SourceOfIncome { get; set; }
    public string CountryOfIncomeSource { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BankStatementResult
{
    public Guid Id { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
    public string MonthName { get; set; }
    public string BankName { get; set; }
    public string AccountNumberLast4 { get; set; }
    public string FileUrl { get; set; }
    public bool? IsReconciled { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class FeatureLimitResult
{
    public bool IsFreeTrial { get; set; }
    public int? MaxIncomeEntries { get; set; }
    public int? MaxExpenseEntries { get; set; }
    public int CurrentIncomeCount { get; set; }
    public int CurrentExpenseCount { get; set; }
    public bool CanAddIncome { get; set; }
    public bool CanAddExpense { get; set; }
    public string Message { get; set; }
}
