using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ExchangeRateRepository : RepositoryCrud<ExchangeRate, int>, IExchangeRateRepository
{
    public ExchangeRateRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<ExchangeRate?> GetRateByCurrencyAndDateAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.CurrencyCode == currencyCode && r.RateDate == date.Date, cancellationToken);
    }

    public async Task<ExchangeRate?> GetLatestRateByCurrencyAsync(string currencyCode, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(r => r.CurrencyCode == currencyCode)
            .OrderByDescending(r => r.RateDate)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IEnumerable<ExchangeRate>> GetRatesByCurrencyAsync(string currencyCode, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(r => r.CurrencyCode == currencyCode)
            .OrderByDescending(r => r.RateDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ExchangeRate>> GetRatesByDateRangeAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(r => r.RateDate >= startDate.Date && r.RateDate <= endDate.Date)
            .OrderByDescending(r => r.RateDate)
            .ThenBy(r => r.CurrencyCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> RateExistsAsync(string currencyCode, DateTime date, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .AnyAsync(r => r.CurrencyCode == currencyCode && r.RateDate == date.Date, cancellationToken);
    }
}
