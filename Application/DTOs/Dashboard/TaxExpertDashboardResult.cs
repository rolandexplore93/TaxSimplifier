namespace Application.DTOs.Dashboard;

public class TaxExpertDashboardResult
{
    public string DashboardType { get; set; } = "TaxExpert";
    public FilingsSummary MyAssignedFilingsSummary { get; set; } = new();
}
