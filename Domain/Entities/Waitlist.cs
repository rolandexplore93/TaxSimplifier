namespace Domain.Entities;

public class Waitlist : BaseEntity<Guid>
{
    public string Email { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
