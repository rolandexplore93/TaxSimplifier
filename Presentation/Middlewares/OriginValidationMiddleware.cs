namespace Presentation.Middlewares;

/// <summary>
/// Server-side API key validation that ensures only authorized frontends can call the API.
/// Requires a matching X-Api-Key header on all /api/ requests.
/// Swagger, health checks, and non-API paths are excluded.
/// </summary>
public class OriginValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _apiKey;
    private readonly ILogger<OriginValidationMiddleware> _logger;

    public OriginValidationMiddleware(
        RequestDelegate next,
        ILogger<OriginValidationMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;

        _apiKey = configuration["FrontendApiKey"]
            ?? throw new InvalidOperationException("Missing some configs.");
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        if (path == null || !path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        // Exempt webhook endpoints — external providers (Paystack) cannot send X-Api-Key
        if (path.StartsWith("/api/webhooks/", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }
        // Exempt payment callback — browser redirect from Paystack cannot send X-Api-Key
        if (path.StartsWith("/api/payment/callback", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        // Allow CORS preflight requests (browser sends OPTIONS without custom headers)
        if (HttpMethods.IsOptions(context.Request.Method))
        {
            await _next(context);
            return;
        }

        var providedKey = context.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrEmpty(providedKey) || providedKey != _apiKey)
        {
            _logger.LogWarning("Blocked request — missing or invalid X-Api-Key. Path: {Path}, IP: {IP}", path, context.Connection.RemoteIpAddress);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { message = "Blocked... Reach out to Support for assistance." });
            return;
        }
        await _next(context);
    }
}
