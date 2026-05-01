using Domain.Entities;

namespace Application.Interfaces;

public interface IVATRemittanceRepository : IRepositoryCrud<VATRemittance, Guid>
{
    /// <summary>
    /// Returns all remittance rows for a given tax filing case and tax year (Jan–Dec).
    /// </summary>
    Task<IEnumerable<VATRemittance>> GetByTaxFilingCaseAndYearAsync(Guid taxFilingCaseId, int taxYear, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all remittance rows for a given tax filing case (all years).
    /// </summary>
    Task<IEnumerable<VATRemittance>> GetByTaxFilingCaseAsync(Guid taxFilingCaseId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single remittance row by tax filing case, tax year and month.
    /// </summary>
    Task<VATRemittance?> GetByMonthAsync(Guid taxFilingCaseId, int taxYear, int vatMonth, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether remittance rows already exist for a given tax filing case and year.
    /// </summary>
    Task<bool> ExistsForYearAsync(Guid taxFilingCaseId, int taxYear, CancellationToken cancellationToken = default);
}
