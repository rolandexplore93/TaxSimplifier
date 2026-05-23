namespace Application.DTOs.Dashboard;

public class TaxPayerDashboardResult
{
    public string DashboardType { get; set; } = "Tax Payer";
    public FilingsSummary MyTaxFilingsSummary { get; set; } = new();
}
