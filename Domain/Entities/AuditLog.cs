using Domain.Common;

namespace Domain.Entities;

public class AuditLog
{
    public Guid AuditLogId { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public string ActionTag { get; set; }
    public Guid UserId { get; set; }
    public ServiceArea ServiceArea { get; set; }
    public Guid? TaxProfileId { get; set; }
    public LogSummary? Summary { get; set; }
}
