using Application.Common;
using Application.Common.Logging;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using System.Text.Json;

namespace Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ILoggerManager _logger;

    public AuditService(IAuditLogRepository auditLogRepository, ILoggerManager logger)
    {
        _auditLogRepository = auditLogRepository;
        _logger = logger;
    }

    public async Task LogAsync(
        string actionTag,
        Guid? userId = null,
        string? userEmail = null,
        List<string>? userRoles = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? taxProfileId = null,
        string? requestObject = null,
        AuditSeverity severity = AuditSeverity.Information)
    {
        try
        {
            var auditLog = new AuditLog
            {
                Id = UUID.CreateVersion7(),
                Timestamp = DateTimeOffset.UtcNow,
                ActionTag = actionTag,
                UserId = userId,
                UserEmail = userEmail,
                UserRoles = userRoles,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                TaxProfileId = taxProfileId,
                RequestObject = requestObject,
                Severity = severity
            };

            await _auditLogRepository.CreateAsync(auditLog);

            var logMessage = $"[AUDIT] {actionTag} | User: {userEmail ?? userId?.ToString() ?? "Anonymous"} | IP: {ipAddress}";
        }
        catch (Exception ex)
        {
            _logger.LogError("Failed to create audit log for action {ActionTag}", ex, actionTag);
            throw;
        }
    }

    public async Task LogWithPayloadAsync(
        string actionTag,
        Guid? userId = null,
        string? userEmail = null,
        List<string>? userRoles = null,
        string? ipAddress = null,
        string? userAgent = null,
        Guid? taxProfileId = null,
        object? requestPayload = null,
        AuditSeverity severity = AuditSeverity.Information)
    {
        var sanitizedPayload = AuditPayloadSanitizer.Sanitize(requestPayload);

        await LogAsync(
            actionTag,
            userId,
            userEmail,
            userRoles,
            ipAddress,
            userAgent,
            taxProfileId,
            sanitizedPayload,
            severity);
    }

    public async Task<IEnumerable<AuditLog>> GetAuditLogsAsync(
        Guid? userId = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int pageNumber = 1,
        int pageSize = 100)
    {
        if (pageNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(pageNumber), "Page number must be greater than 0.");

        if (pageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than 0.");

        var allLogs = await _auditLogRepository.GetAllAsync();

        var query = allLogs.AsEnumerable();

        if (userId.HasValue)
            query = query.Where(a => a.UserId == userId.Value);

        if (fromDate.HasValue)
            query = query.Where(a => a.Timestamp >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.Timestamp <= toDate.Value);


        return query
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);
    }
}
