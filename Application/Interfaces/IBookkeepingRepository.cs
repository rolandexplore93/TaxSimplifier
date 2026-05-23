using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

public interface IBookkeepingRepository : IRepositoryCrud<Bookkeeping, Guid>
{
    Task<IEnumerable<Bookkeeping>> GetByTaxFilingCaseIdAsync(Guid taxFilingCaseId);
    Task<IEnumerable<Bookkeeping>> GetByUserIdAsync(Guid userId);
    Task<IEnumerable<Bookkeeping>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<IEnumerable<Bookkeeping>> GetByTypeAsync(Guid taxFilingCaseId, BookkeepingType type);
    Task<BookkeepingCounts> GetBookkeepingCountsAsync(Guid taxFilingCaseId);

    /// <summary>
    /// Returns all bookkeeping records for a tax filing case that have a non-zero VAT amount
    /// ordered by transaction date descending, with DB-level pagination.
    /// </summary>
    Task<(IEnumerable<Bookkeeping> items, int totalCount)> GetVatRecordsAsync(
        Guid taxFilingCaseId,
        int month,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns per-month aggregated VAT totals for an entire tax year via a single GROUP BY MONTH query.
    /// Only months that have at least one record with non-zero VAT are returned — the caller fills the gaps for a full 12-month grid.
    /// </summary>
    Task<IEnumerable<VatMonthTotals>> GetVatYearTotalsAsync(
        Guid taxFilingCaseId,
        int taxYear,
        CancellationToken cancellationToken = default);
}

public record BookkeepingCounts(int TotalCount, int AIAssistedCount);
public record VatMonthTotals(int Month, decimal OutputVAT, decimal InputVAT, decimal NetVAT);
