using Domain.Entities;

namespace Application.Interfaces;

public interface IExchangeRateService
{
    Task<ExchangeRate?> GetApplicableRateAsync(string currencyCode, DateTime transactionDate, CancellationToken cancellationToken = default);
    Task<IEnumerable<ExchangeRate>> GetAllRatesForDateAsync(DateTime date, CancellationToken cancellationToken = default);
    void InvalidateCache(string? currencyCode = null);
}
