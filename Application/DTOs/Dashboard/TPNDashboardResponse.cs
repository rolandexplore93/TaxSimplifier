namespace Application.DTOs.Dashboard;

public class TPNDashboardResponse
{
    public string DashboardType { get; set; } = "Tax Practitioner";

    public TPNFilingsSummary TaxFilingRequestsSummary { get; set; } = new();

    // Only include the most recent last 10 tax filing cases
    public List<TPNRecentTaxFilingActivity> RecentActivities { get; set; } = new();
}



