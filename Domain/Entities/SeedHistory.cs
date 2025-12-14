namespace Domain.Entities;

public class SeedHistory : BaseEntity<int>
{
    public string SeedName { get; set; }
    public DateTime SeededAt { get; set; }
    public string SeededBy { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
