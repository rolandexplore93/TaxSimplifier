using Microsoft.Extensions.Caching.Memory;
using Presentation.Middlewares.RateLimitingOptions;

namespace Presentation.Middlewares;

public class FixedWindowRateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private readonly ILogger<FixedWindowRateLimitingMiddleware> _logger;
    private readonly FixedWindowRateLimitOptions _options;

    public FixedWindowRateLimitingMiddleware(RequestDelegate next, IMemoryCache cache, 
        ILogger<FixedWindowRateLimitingMiddleware> logger, FixedWindowRateLimitOptions options)
    {
        _next = next;
        _cache = cache;
        _logger = logger;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.ToString();
        // Check if path is within the protected paths
        if (!_options.ProtectedPaths.Any(p => path.Contains(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        var ip = context.Items["UserIP"]?.ToString();
        if (string.IsNullOrEmpty(ip))
        {
            _logger.LogWarning("Unable to resolve client IP for rate-limited path: {Path}", path);
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("Unable to identify client.");
            return;
        }

        var cacheKey = $"rate-limit-{ip}-{path}";

        var now = DateTime.UtcNow;
        var windowStart = now.AddMinutes(-_options.WindowMinutes);
        var entry = _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_options.WindowMinutes);
            return new FixedWindowRateLimitEntry
            {
                Count = 0,
                WindowStart = now
            };
        });

        if (entry.WindowStart < windowStart)
        {
            // Reset for new window
            entry.Count = 0;
            entry.WindowStart = now;
        }

        entry.Count++;

        if (entry.Count > _options.MaxRequests)
        {
            _logger.LogWarning("IP {IP} exceeded rate limit for {Path}", ip, path);
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            await context.Response.WriteAsync("Rate limit exceeded. Try again later.");
            return;
        }

        _cache.Set(cacheKey, entry, TimeSpan.FromMinutes(_options.WindowMinutes));
        await _next(context);
    }

}
