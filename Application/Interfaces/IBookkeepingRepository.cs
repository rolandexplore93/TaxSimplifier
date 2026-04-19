using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface IBookkeepingRepository : IRepositoryCrud<Bookkeeping, Guid>
{
    Task<IEnumerable<Bookkeeping>> GetByTaxFilingCaseIdAsync(Guid taxFilingCaseId);
    Task<IEnumerable<Bookkeeping>> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<Bookkeeping>> GetByTypeAsync(Guid taxFilingCaseId, BookkeepingType type);
    Task<BookkeepingCounts> GetBookkeepingCountsAsync(Guid taxFilingCaseId);
}

public record BookkeepingCounts(int TotalCount, int AIAssistedCount);
