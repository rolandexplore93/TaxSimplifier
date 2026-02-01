namespace Application.DTOs.Dashboard;

public class FilingsSummary
{
    public int TotalFilings { get; set; }
    public int TotalCompletedFilings { get; set; }
    public int TotalUncompletedFilings { get; set; }
}

public class TeamMemberPerformance
{
    public string TaxExpertName { get; set; } = string.Empty;
    public Guid TaxExpertId { get; set; }
    public int TotalAssignedFilings { get; set; }
    public int TotalCompletedFilings { get; set; }
    public int TotalUncompletedFilings { get; set; }
}
