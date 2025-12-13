using Application.Interfaces;
using AutoMapper;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class AuditLogRepository : RepositoryCrud<AuditLog, Guid, AuditLogDB>, IAuditLogRepository
{
    public AuditLogRepository(ApplicationDbContext dbContext, IMapper mapper) : base(dbContext, mapper)
    {
    }

    public async Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId, int pageNumber = 1, int pageSize = 100)
    {
        var logs = await _dbSet
              .Where(a => a.UserId == userId)
              .OrderByDescending(a => a.Timestamp)
              .Skip((pageNumber - 1) * pageSize)
              .Take(pageSize)
              .ToListAsync();

        return logs.Select(MapToEntity);
    }

    public async Task<IEnumerable<AuditLog>> GetByActionTagAsync(string actionTag, int pageNumber = 1, int pageSize = 100)
    {
        var logs = await _dbSet
            .Where(a => a.ActionTag == actionTag)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return logs.Select(MapToEntity);
    }

    public async Task<IEnumerable<AuditLog>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, int pageNumber = 1, int pageSize = 100)
    {
        var logs = await _dbSet
            .Where(a => a.Timestamp >= fromDate && a.Timestamp <= toDate)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return logs.Select(MapToEntity);
    }

    public async Task<IEnumerable<AuditLog>> GetSecurityEventsAsync(int pageNumber = 1, int pageSize = 100)
    {
        var logs = await _dbSet
            .Where(a => a.Severity == AuditSeverity.Security || a.Severity == AuditSeverity.Critical)
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return logs.Select(MapToEntity);
    }
}
