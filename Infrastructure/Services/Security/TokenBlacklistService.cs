using Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;

namespace Infrastructure.Services.Security;

/// <inheritdoc cref="ITokenBlacklistService"/>
public class TokenBlacklistService : ITokenBlacklistService
{
    private readonly IMemoryCache _cache;
    private const string Prefix = "token_blacklist:";

    public TokenBlacklistService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void BlacklistToken(string jti, TimeSpan expiry)
    {
        _cache.Set($"{Prefix}{jti}", true, expiry);
    }

    public bool IsBlacklisted(string jti)
    {
        return _cache.TryGetValue($"{Prefix}{jti}", out _);
    }
}
