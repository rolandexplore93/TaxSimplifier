using Domain.Enums;

namespace Domain.Aggregations;

public class TaxFilingCaseDetailView
{
    public Guid TaxFilingCaseId { get; set; }
    public string InternalReferenceNo { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string ClientFirstName { get; set; } = string.Empty;
    public string ClientLastName { get; set; } = string.Empty;
    public string TaxCategoryName { get; set; } = string.Empty;
    public string FMTClassName { get; set; } = string.Empty;
    public int TaxYear { get; set; }
    public SubscriptionStatus SubscriptionStatus { get; set; }
    public TaxFilingStatus TaxFilingStatus { get; set; }
    public ClearedForTaxFiling ClearedForTaxFiling { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public string? AssignedToFirstName { get; set; }
    public string? AssignedToLastName { get; set; }
    public DateTime CreatedAt { get; set; }
}
