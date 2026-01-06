using Domain.Entities;

namespace Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(
        string actionTag,
        Guid? userId = null,
        string? userEmail = null,
        List<string>? userRoles = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? taxProfileId = null,
        string? requestObject = null,
        AuditSeverity severity = AuditSeverity.Information);

    Task LogWithPayloadAsync(
        string actionTag,
        Guid? userId = null,
        string? userEmail = null,
        List<string>? userRoles = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? taxProfileId = null,
        object? requestPayload = null,
        AuditSeverity severity = AuditSeverity.Information);

    Task<IEnumerable<AuditLog>> GetAuditLogsAsync(
        Guid? userId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int pageNumber = 1,
        int pageSize = 100);
}
