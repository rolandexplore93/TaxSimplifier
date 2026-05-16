namespace Presentation.Helpers;

public static class AuthCookieHelper
{
    public const string RefreshTokenCookieName = "FMTrefreshToken";
    public const string AccessTokenCookieName = "FMTaccessToken";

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

    /// <summary>
    /// Creates secure cookie options for access token.
    /// Shorter expiry than refresh token - matches access token lifetime.
    /// </summary>
    public static CookieOptions CreateAccessTokenCookieOptions(bool isDevelopment, DateTimeOffset? expires = null)
    {
        return new CookieOptions
        {
            HttpOnly = true,  // XSS protection - JavaScript cannot access
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = expires ?? DateTimeOffset.UtcNow.AddMinutes(30),
            Path = "/",
            Domain = null,
            IsEssential = true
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

    public static void SetAccessTokenCookie(HttpResponse response, string accessToken, DateTime expires, bool isDevelopment)
    {
        response.Cookies.Append(
            AccessTokenCookieName,
            accessToken,
            CreateAccessTokenCookieOptions(isDevelopment, new DateTimeOffset(expires))
        );
    }

    public static string? GetRefreshTokenFromCookie(HttpRequest request)
    {
        return request.Cookies[RefreshTokenCookieName];
    }

    public static string? GetAccessTokenFromCookie(HttpRequest request)
    {
        return request.Cookies[AccessTokenCookieName];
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

    public static void ClearAccessTokenCookie(HttpResponse response)
    {
        response.Cookies.Delete(AccessTokenCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/"
        });
    }
}

