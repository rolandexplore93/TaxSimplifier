namespace Application.DTOs.TaxReturn;

public class ScannedReceiptResult
{
    public string? Category { get; set; }
    public string? Description { get; set; }
    public decimal? SubtotalAmount { get; set; }
    public decimal? VATAmount { get; set; }
    public decimal? TotalAmount { get; set; }
    public string? Currency { get; set; }
    public DateTime? TransactionDate { get; set; }
    public string? SourceOfIncome { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Vendor { get; set; }
    public List<ScannedReceiptItem>? Items { get; set; }
    public int? NumberOfItems { get; set; }

    /// <summary>
    /// Whether the AI extraction passed post-validation checks
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// True if the extraction had validation issues that could not be resolved after retry
    /// </summary>
    public bool IsLowConfidence { get; set; }

    /// <summary>
    /// Validation warnings or notes about the extraction
    /// </summary>
    public List<string>? Warnings { get; set; }

    /// <summary>
    /// OpenAI token usage for cost tracking
    /// </summary>
    public int? TokensUsed { get; set; }
}

public class ScannedReceiptItem
{
    public string? ItemName { get; set; }
    public decimal Amount { get; set; }
}
