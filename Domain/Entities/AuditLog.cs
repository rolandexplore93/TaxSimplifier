using Domain.Common;

namespace Domain.Entities;

public class AuditLog : BaseEntity<Guid>
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string ActionTag { get; set; }
    public Guid? UserId { get; set; }
    public string? UserEmail { get; set; }
    public List<string>? UserRoles { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public Guid? TaxProfileId { get; set; }
    public string? RequestObject { get; set; }
    public AuditSeverity Severity { get; set; } = AuditSeverity.Information;
}

public enum AuditSeverity
{
    Information = 0,
    Warning = 1,
    Critical = 2,
    Security = 3
}
