namespace Application.DTOs.User;

public class TPCData
{
    public Guid UserId { get; set; }
    public string Fullname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int TaxProfilesCount { get; set; }
    public bool AccountStatus { get; set; }
    public DateTime MemberSince { get; set; }
    public List<TPCTaxProfileSummary> TaxProfiles { get; set; } = new();
}

public class TPCTaxProfileSummary
{
    public Guid TaxProfileId { get; set; }
    public string TaxInternalReferenceNo { get; set; } = string.Empty;
    public string TaxCategory { get; set; } = string.Empty;
    public string SubscriptionStatus { get; set; } = string.Empty;
    public int TaxYear { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string TaxFilingStatus { get; set; } = string.Empty;
}