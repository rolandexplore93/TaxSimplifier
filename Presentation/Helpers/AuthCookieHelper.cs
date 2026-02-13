namespace Presentation.Helpers;

public static class AuthCookieHelper
{
    public const string RefreshTokenCookieName = "FMTrefreshToken";

    /// <summary>
    /// Creates secure cookie options for refresh token.
    /// NB: For cross-origin requests with credentials, SameSite must be None and Secure must be true.
    /// </summary>
    public static CookieOptions CreateRefreshTokenCookieOptions(bool isDevelopment, DateTimeOffset? expires = null)
    {
        return new CookieOptions
        {
            HttpOnly = true,  // XSS protection - JavaScript cannot access 
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = expires ?? DateTimeOffset.UtcNow.AddDays(7),
            Path = "/",        
            Domain = null,      // Same domain only
            IsEssential = true  // Essential for authentication
        };
    }

    public static void SetRefreshTokenCookie(HttpResponse response, string refreshToken, DateTimeOffset expires, bool isDevelopment)
    {
        response.Cookies.Append(
            RefreshTokenCookieName,
            refreshToken,
            CreateRefreshTokenCookieOptions(isDevelopment, expires)
        );
    }

    public static string? GetRefreshTokenFromCookie(HttpRequest request)
    {
        return request.Cookies[RefreshTokenCookieName];
    }

    public static void ClearRefreshTokenCookie(HttpResponse response)
    {
        response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/"
        });
    }
}
