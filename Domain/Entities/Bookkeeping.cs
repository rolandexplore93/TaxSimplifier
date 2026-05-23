using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Bookkeeping record for income (inflow) and expenses
/// </summary>
public class Bookkeeping : BaseEntity<Guid>
{
    public Guid Id { get; set; }

    /// <summary>
    /// User who owns this bookkeeping record
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Tax filing case this record belongs to
    /// </summary>
    public Guid TaxFilingCaseId { get; set; }

    /// <summary>
    /// Type of bookkeeping entry (Inflow or Expense)
    /// </summary>
    public BookkeepingType BookkeepingType { get; set; }

    /// <summary>
    /// Category of the transaction (e.g., "Sales", "Rent", "Utilities")
    /// </summary>
    public string Category { get; set; }

    /// <summary>
    /// Description of the transaction
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Number of items in this bookkeeping record (null for Inflow, required for Expense)
    /// </summary>
    public int? NumberOfItems { get; set; }

    /// <summary>
    /// Subtotal amount before VAT (in original currency)
    /// For expenses with items, this should equal sum of item amounts
    /// </summary>
    public decimal SubtotalAmount { get; set; }

    /// <summary>
    /// VAT amount (in original currency)
    /// </summary>
    public decimal VATAmount { get; set; }

    /// <summary>
    /// Total amount (Subtotal + VAT) in original currency
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Currency code (default: NGN)
    /// </summary>
    public string Currency { get; set; } = "NGN";

    /// <summary>
    /// Conversion rate from CBN CentralRate (null if currency is NGN)
    /// </summary>
    public decimal? ConversionRate { get; set; }

    /// <summary>
    /// Subtotal amount converted to Naira (null if currency is NGN)
    /// </summary>
    public decimal? SubtotalAmountNaira { get; set; }

    /// <summary>
    /// VAT amount converted to Naira (null if currency is NGN)
    /// </summary>
    public decimal? VATAmountNaira { get; set; }

    /// <summary>
    /// Total amount converted to Naira (null if currency is NGN)
    /// </summary>
    public decimal? TotalAmountNaira { get; set; }

    /// <summary>
    /// Date of the transaction
    /// </summary>
    public DateTime TransactionDate { get; set; }

    /// <summary>
    /// How this entry was created (Manual or AIAssisted)
    /// </summary>
    public EntryMethod EntryMethod { get; set; } = EntryMethod.Manual;

    /// <summary>
    /// Whether file/receipt has been uploaded
    /// </summary>
    public bool IsFileUploaded { get; set; }

    /// <summary>
    /// When the record was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When the record was last modified
    /// </summary>
    public DateTime? ModifiedAt { get; set; }

    /// <summary>
    /// Source of income (for Inflow type)
    /// </summary>
    public string? SourceOfIncome { get; set; }

    /// <summary>
    /// Country where income was earned (for Inflow type)
    /// </summary>
    public string? CountryOfIncomeSource { get; set; }

    /// <summary>
    /// Whether at least one item in this expense is marked as deductible
    /// True if any item has IsDeductible = true. Only applicable for Expense type.
    /// </summary>
    public bool? HasDeductibleItems { get; set; }

    /// <summary>
    /// Whether this record has been reconciled
    /// </summary>
    public bool? IsReconciled { get; set; }

    /// <summary>
    /// Payment method used for this transaction
    /// </summary>
    public PaymentMethod? PaymentMethod { get; set; }

    /// <summary>
    /// Vendor or supplier name (for Expense type)
    /// </summary>
    public string? Vendor { get; set; }

    /// <summary>
    /// Status of the bookkeeping entry in the review workflow
    /// </summary>
    public BookkeepingEntryStatus BookkeepingEntryStatus { get; set; } = BookkeepingEntryStatus.Draft;

    /// <summary>
    /// Navigation property to User
    /// </summary>
    public virtual User? User { get; set; }

    /// <summary>
    /// Navigation property to TaxFilingCase
    /// </summary>
    public virtual TaxFilingCase? TaxFilingCase { get; set; }

    /// <summary>
    /// Navigation property to BookkeepingItems
    /// </summary>
    public virtual ICollection<BookkeepingItem> Items { get; set; } = new List<BookkeepingItem>();
}
