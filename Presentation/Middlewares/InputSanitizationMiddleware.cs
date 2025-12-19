using System.Text;
using System.Text.RegularExpressions;

namespace Presentation.Middlewares;

/// <summary>
/// Middleware to detect and block potentially malicious input (SQL Injection, XSS, etc.)
/// This is a defense-in-depth measure - EF Core already protects against SQL injection
/// </summary>
public class InputSanitizationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<InputSanitizationMiddleware> _logger;

    // Patterns for common attack vectors
    private static readonly Regex SqlInjectionPattern = new(
        @"(\b(SELECT|INSERT|UPDATE|DELETE|DROP|CREATE|ALTER|EXEC|EXECUTE|SCRIPT|JAVASCRIPT|UNION|OR|AND)\b.*?[\-;])|([;'\-\-])|(<script|<iframe|javascript:)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex XssPattern = new(
           @"<script|<iframe|javascript:|onerror=|onload=|eval\(|expression\(",
           RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Paths to skip (file uploads, etc.)
    private static readonly string[] SkipPaths = new[]
    {
        "/swagger",
        "/health"
    };

    public InputSanitizationMiddleware(RequestDelegate next, ILogger<InputSanitizationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip for certain paths
        if (SkipPaths.Any(path => context.Request.Path.StartsWithSegments(path)))
        {
            await _next(context);
            return;
        }

        // Check query string
        if (context.Request.QueryString.HasValue)
        {
            var queryString = context.Request.QueryString.Value;
            if (ContainsMaliciousContent(queryString))
            {
                _logger.LogWarning(
                    "Potential attack detected in query string from IP {IP}: {QueryString}",
                    context.Connection.RemoteIpAddress,
                    queryString);

                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Invalid request. Request contains potentially malicious content.",
                    data = (object?)null
                });
                return;
            }
        }

        // Check request body (for POST/PUT/PATCH)
        if (context.Request.Method != HttpMethods.Get &&
            context.Request.Method != HttpMethods.Delete &&
            context.Request.ContentType?.Contains("application/json") == true)
        {
            // Enable buffering to allow multiple reads
            context.Request.EnableBuffering();

            using var reader = new StreamReader(
                context.Request.Body,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);

            var body = await reader.ReadToEndAsync();

            // Reset stream position for next middleware
            context.Request.Body.Position = 0;

            if (!string.IsNullOrEmpty(body) && ContainsMaliciousContent(body))
            {
                _logger.LogWarning(
                    "Potential attack detected in request body from IP {IP}: {Body}",
                    context.Connection.RemoteIpAddress,
                    body.Length > 200 ? body.Substring(0, 200) + "..." : body);

                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    message = "Invalid request. Request contains potentially malicious content.",
                    data = (object?)null
                });
                return;
            }
        }

        await _next(context);
    }

    private bool ContainsMaliciousContent(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        // Check for SQL injection patterns
        if (SqlInjectionPattern.IsMatch(input))
        {
            _logger.LogWarning("SQL Injection pattern detected: {Input}",
              input.Length > 100 ? input.Substring(0, 100) + "..." : input);
            return true;
        }

        // Check for XSS patterns
        if (XssPattern.IsMatch(input))
        {
            _logger.LogWarning("XSS pattern detected: {Input}",
               input.Length > 100 ? input.Substring(0, 100) + "..." : input);
            return true;
        }

        return false;
    }
}
