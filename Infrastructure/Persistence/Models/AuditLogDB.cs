using Domain.Common;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Infrastructure.Persistence.Models;

[Table("AuditLogs")]
public class AuditLogDB
{
    [Key]
    public Guid AuditLogId { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public string ActionTag { get; set; }
    public Guid UserId { get; set; }
    public ServiceArea ServiceArea { get; set; }
    public Guid? TaxProfileId { get; set; }
    public string? SummaryJSON { get; set; }
}
