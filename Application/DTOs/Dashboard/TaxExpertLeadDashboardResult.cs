namespace Application.DTOs.Dashboard;

public class TaxExpertLeadDashboardResult
{
    public string DashboardType { get; set; } = "TaxExpertLead";
    public FilingsSummary MyAssignedFilingsSummary { get; set; } = new();
    public FilingsSummary TaxFilingRequestsSummary { get; set; } = new();
    public List<TeamMemberPerformance> TeamPerformance { get; set; } = new();
    public int UnAssignedFilingsCount { get; set; }
}
