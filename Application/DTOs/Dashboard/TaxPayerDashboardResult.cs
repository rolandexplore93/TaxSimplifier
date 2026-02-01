namespace Application.DTOs.Dashboard;

public class TaxPayerDashboardResult
{
    public string DashboardType { get; set; } = "TaxPayer";
    public FilingsSummary MyTaxFilingsSummary { get; set; } = new();
}
