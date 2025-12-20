namespace Presentation.Helpers;

/// <summary>
/// Helper class for managing secure authentication cookies
/// </summary>
public static class AuthCookieHelper
{
    public const string RefreshTokenCookieName = "FMTrefreshToken";

    /// <summary>
    /// Creates secure cookie options for refresh token
    /// </summary>
    public static CookieOptions CreateRefreshTokenCookieOptions(DateTimeOffset? expires = null)
    {
        return new CookieOptions
        {
            HttpOnly = true,  // XSS protection - JavaScript cannot access
            Secure = false,    // HTTPS only (production - true), Dev (false)
            SameSite = SameSiteMode.Lax,  // CSRF protection ... Prod (Strict), Dev (Lax)    
            Expires = expires ?? DateTimeOffset.UtcNow.AddMinutes(15),
            Path = "/api/auth",        // Limit cookie scope to auth endpoints
            Domain = null,      // Same domain only
            IsEssential = true         // Essential for authentication (GDPR compliance)
        };
    }

    /// <summary>
    /// Sets refresh token as HttpOnly cookie
    /// </summary>
    public static void SetRefreshTokenCookie(HttpResponse response, string refreshToken, DateTimeOffset expires)
    {
        response.Cookies.Append(
            RefreshTokenCookieName,
            refreshToken,
            CreateRefreshTokenCookieOptions(expires)
        );
    }

    /// <summary>
    /// Gets refresh token from HttpOnly cookie
    /// </summary>
    public static string? GetRefreshTokenFromCookie(HttpRequest request)
    {
        return request.Cookies[RefreshTokenCookieName];
    }

    /// <summary>
    /// Clears refresh token cookie (for logout)
    /// </summary>
    public static void ClearRefreshTokenCookie(HttpResponse response)
    {
        response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth"
        });
    }
}
