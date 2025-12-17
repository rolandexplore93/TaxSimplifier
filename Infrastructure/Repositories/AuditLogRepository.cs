using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for AuditLog entity
/// REFACTORED: Now uses 2-parameter pattern (no separate AuditLogDB model)
/// </summary>
public class AuditLogRepository : RepositoryCrud<AuditLog, Guid>, IAuditLogRepository
{
    public AuditLogRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId, int pageNumber = 1, int pageSize = 100)
    {
        // REFACTORED: No mapping needed - working directly with AuditLog entity
        return await _dbSet
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetByActionTagAsync(string actionTag, int pageNumber = 1, int pageSize = 100)
    {
        return await _dbSet
            .Where(a => a.ActionTag == actionTag)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, int pageNumber = 1, int pageSize = 100)
    {
        return await _dbSet
            .Where(a => a.Timestamp >= fromDate && a.Timestamp <= toDate)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetSecurityEventsAsync(int pageNumber = 1, int pageSize = 100)
    {
        return await _dbSet
            .Where(a => a.Severity == AuditSeverity.Security || a.Severity == AuditSeverity.Critical)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }
}
