namespace Application.DTOs.Dashboard;

public class TaxExpertLeadDashboardResult
{
    public string DashboardType { get; set; } = "Tax Expert Lead";
    public AssignmentSummary AssignmentSummary { get; set; } = new();
    public FilingsSummary TaxFilingRequestsSummary { get; set; } = new();
    public List<TeamMemberPerformance> TeamPerformance { get; set; } = new();

    // Only include the most recent last 10 tax filing cases
    public List<RecentTaxFilingActivity> RecentActivities { get; set; } = new();
}

public class AssignmentSummary
{
    // Number of filings assigned to this tax expert lead
    public int AssignedToSelf { get; set; }
    // Number of filings assigned to other TE and TEL in the team
    public int AssignedToTeam { get; set; }
    public int TotalUnassigned { get; set; }
}

public class TeamMemberPerformance
{
    public string TaxExpertName { get; set; } = string.Empty;
    public Guid TaxExpertId { get; set; }
    public int TotalAssignedFilings { get; set; }
    public int TotalCompletedFilings { get; set; }
    public int TotalUncompletedFilings { get; set; }
}

// recent activity feed item
public class RecentTaxFilingActivity
{
    public string TaxPayerName { get; set; } = string.Empty;
    public string TaxCategoryName { get; set; } = string.Empty;
    public string BusinessName { get; set; } = "N/A";
    public string TaxFilingStatus { get; set; } = string.Empty;
    public string AssignedTo { get; set; } = string.Empty;
    public DateTime LastActivity { get; set; }
}