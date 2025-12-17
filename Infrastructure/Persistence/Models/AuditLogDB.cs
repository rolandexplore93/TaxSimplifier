// REFACTORING NOTE: This file is COMMENTED OUT
// This DB model is no longer needed - we now use AuditLog entity directly in the database
// See: Domain/Entities/AuditLog.cs
// See: Infrastructure/Persistence/Configurations/AuditLogConfiguration.cs
// See: Infrastructure/Repositories/AuditLogRepository.cs
// You can delete this file after confirming everything works

/*
using Application.Common.Mappings;
using Domain.Common;
using Domain.Entities;

namespace Infrastructure.Persistence.Models;

public class AuditLogDB : IDatabaseModel<Guid>, IMapFrom<AuditLog>
{
  public Guid Id { get; set; }
   public DateTimeOffset Timestamp { get; set; }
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
*/
