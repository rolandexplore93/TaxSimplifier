namespace Application.Interfaces;

/// <summary>
/// Service to manage blacklisted JWT access tokens.
/// Tokens are blacklisted on logout or when security violations are detected (e.g., IP mismatch).
/// Entries auto-expire when the token would have expired naturally.
/// </summary>
public interface ITokenBlacklistService
{
    void BlacklistToken(string jti, TimeSpan expiry);
    bool IsBlacklisted(string jti);
}
