namespace Application.DTOs.Dashboard;

public class TaxExpertDashboardResult
{
    public string DashboardType { get; set; } = "Tax Expert";
    public FilingsSummary MyAssignedFilingsSummary { get; set; } = new();
}
