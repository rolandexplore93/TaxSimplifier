namespace Presentation.Middlewares;

/// <summary>
/// Middleware to add security headers to all responses
/// Protects against XSS, Clickjacking, MIME-sniffing, etc.
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Content Security Policy (CSP) - Prevents XSS
        // Adjust this based on frontend needs
        context.Response.Headers.Add("Content-Security-Policy",
            "default-src 'self'; " +
            "script-src 'self' 'unsafe-inline' 'unsafe-eval'; " +
            "style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data: https:; " +
            "font-src 'self' data:; " +
            "connect-src 'self' https://filemytax.ng https://www.filemytax.ng; " +
            "frame-ancestors 'none';");

        // X-Content-Type-Options - Prevents MIME-sniffing
        context.Response.Headers.Add("X-Content-Type-Options", "nosniff");

        // X-Frame-Options - Prevents Clickjacking
        context.Response.Headers.Add("X-Frame-Options", "DENY");

        // X-XSS-Protection - Legacy XSS protection (for older browsers)
        context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");

        // Referrer-Policy - Controls referrer information
        context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");

        // Permissions-Policy - Controls browser features
        context.Response.Headers.Add("Permissions-Policy",
            "geolocation=(), " +
            "microphone=(), " +
            "camera=()");

        // Strict-Transport-Security (HSTS) - Enforce HTTPS
        if (context.Request.IsHttps)
        {
            context.Response.Headers.Add("Strict-Transport-Security",
             "max-age=31536000; includeSubDomains; preload");
        }

        await _next(context);
    }
}
