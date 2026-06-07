namespace Application.DTOs.Dashboard;

public class TPCDashboardResponse
{
    public string DashboardType { get; set; } = "Tax Practitioner Client";
    public FilingsSummary MyTaxFilingsSummary { get; set; } = new();
}
