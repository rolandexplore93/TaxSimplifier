namespace Application.DTOs.Dashboard;

public class FilingsSummary
{
    public int TotalFilings { get; set; }
    public int TotalPaidFilings { get; set; }
    public int TotalCompletedFilings { get; set; }
    public int TotalUncompletedFilings { get; set; }
}

public class TPNFilingsSummary
{
    public int TotalClients { get; set; }
    public int TotalActivatedTaxProfiles { get; set; }
    public int TotalPendingTaxProfiles { get; set; }
    public int TotalCompletedFilings { get; set; }
    public int TotalUncompletedFilings { get; set; }
}

public class TPNRecentTaxFilingActivity
{
    public string TaxInternalReferenceNo { get; set; } = string.Empty;
    public string TaxPayerName { get; set; } = string.Empty;
    public string TaxCategoryName { get; set; } = string.Empty;
    public string BusinessName { get; set; } = "N/A";
    public string TaxFilingStatus { get; set; } = string.Empty;
    public DateTime LastActivity { get; set; }
}