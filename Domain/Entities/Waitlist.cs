namespace Domain.Entities;

public class Waitlist : BaseEntity<int>
{
    public string Email { get; set; }
    public string? IPAddress { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
