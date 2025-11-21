namespace Domain.Entities;

public class Waitlist : BaseEntity<int>
{
    public string Email { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
