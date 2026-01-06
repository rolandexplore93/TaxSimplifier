using Application.Common.Logging;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Services;

public class ExchangeRateService : IExchangeRateService
{
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IMemoryCache _cache;
    private readonly ILoggerManager _logger;

    private const string CacheKeyPrefix = "ExchangeRate_";
    private const string AllRatesCacheKeyPrefix = "ExchangeRates_All_";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(24);

    public ExchangeRateService(
        IExchangeRateRepository exchangeRateRepository,
        IMemoryCache cache,
        ILoggerManager logger)
    {
        _exchangeRateRepository = exchangeRateRepository;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ExchangeRate?> GetApplicableRateAsync(string currencyCode, DateTime transactionDate, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            return null;
        }

        var normalizedCurrencyCode = currencyCode.ToUpperInvariant();
        var dateOnly = transactionDate.Date;
        var cacheKey = $"{CacheKeyPrefix}{normalizedCurrencyCode}_{dateOnly:yyyyMMdd}";

        if (_cache.TryGetValue(cacheKey, out ExchangeRate? cachedRate))
        {
            _logger.LogInfo("Cache hit for exchange rate: {CurrencyCode} on {Date}", normalizedCurrencyCode, dateOnly);
            return cachedRate;
        }

        var rate = await _exchangeRateRepository.GetRateByCurrencyAndDateAsync(normalizedCurrencyCode, dateOnly, cancellationToken);

        if (rate == null)
        {
            _logger.LogInfo("Exact rate not found for {CurrencyCode} on {Date}, falling back to latest available rate", 
                normalizedCurrencyCode, dateOnly);
            
            rate = await _exchangeRateRepository.GetLatestRateByCurrencyAsync(normalizedCurrencyCode, cancellationToken);

            if (rate != null)
            {
                _logger.LogInfo("Using fallback rate from {RateDate} for {CurrencyCode}", rate.RateDate, normalizedCurrencyCode);
            }
        }

        if (rate != null)
        {
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(CacheDuration)
                .SetSlidingExpiration(TimeSpan.FromHours(6));

            _cache.Set(cacheKey, rate, cacheOptions);
        }

        return rate;
    }

    public async Task<IEnumerable<ExchangeRate>> GetAllRatesForDateAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var dateOnly = date.Date;
        var cacheKey = $"{AllRatesCacheKeyPrefix}{dateOnly:yyyyMMdd}";

        if (_cache.TryGetValue(cacheKey, out IEnumerable<ExchangeRate>? cachedRates) && cachedRates != null)
        {
            return cachedRates;
        }

        var rates = await _exchangeRateRepository.GetRatesByDateRangeAsync(dateOnly, dateOnly, cancellationToken);

        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(CacheDuration)
            .SetSlidingExpiration(TimeSpan.FromHours(6));

        _cache.Set(cacheKey, rates, cacheOptions);

        return rates;
    }

    public void InvalidateCache(string? currencyCode = null)
    {
        if (!string.IsNullOrWhiteSpace(currencyCode))
        {
            _logger.LogInfo("Invalidating cache for currency: {CurrencyCode}", currencyCode);
        }
        else
        {
            _logger.LogInfo("Full exchange rate cache invalidation requested");
        }
    }
}
