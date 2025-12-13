using Domain.Common;
using Domain.Entities;

namespace Application.Interfaces;

public interface IAuditLogRepository : IRepositoryCrud<AuditLog, Guid>
{
    Task<IEnumerable<AuditLog>> GetByUserIdAsync(Guid userId, int pageNumber = 1, int pageSize = 100);
    Task<IEnumerable<AuditLog>> GetByActionTagAsync(string actionTag, int pageNumber = 1, int pageSize = 100);
    Task<IEnumerable<AuditLog>> GetByDateRangeAsync(DateTime fromDate, DateTime toDate, int pageNumber = 1, int pageSize = 100);
    Task<IEnumerable<AuditLog>> GetSecurityEventsAsync(int pageNumber = 1, int pageSize = 100);
}
