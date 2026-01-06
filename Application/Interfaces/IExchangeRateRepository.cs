using Domain.Entities;

namespace Application.Interfaces;

public interface IExchangeRateRepository : IRepositoryCrud<ExchangeRate, int>
{
    Task<ExchangeRate?> GetRateByCurrencyAndDateAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);
    Task<ExchangeRate?> GetLatestRateByCurrencyAsync(string currencyCode, CancellationToken cancellationToken = default);
    Task<IEnumerable<ExchangeRate>> GetRatesByCurrencyAsync(string currencyCode, CancellationToken cancellationToken = default);
    Task<IEnumerable<ExchangeRate>> GetRatesByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    Task<bool> RateExistsAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default);
}
