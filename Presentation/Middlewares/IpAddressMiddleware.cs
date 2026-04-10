using Serilog.Context;

namespace Presentation.Middlewares;

public class IpAddressMiddleware(RequestDelegate _next)
{
    private const string CorrelationIdHeader = "X-Correlation-ID";
    private const string IpKey = "UserIP";
    private const string CorrelationKey = "CorrelationID";
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.NewGuid().ToString();
        var ipAddress = context.Connection.RemoteIpAddress?.ToString();

        // Extract the original client IP from X-Forwarded-For header when behind a proxy.
        // Format: "client_ip, proxy1_ip, proxy2_ip" — the leftmost entry is the real client.
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            var firstIp = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)[0];
            if (!string.IsNullOrEmpty(firstIp))
                ipAddress = firstIp;
        }
        context.Items[IpKey] = ipAddress;
        context.Items[CorrelationKey] = correlationId;
        context.Response.Headers[CorrelationIdHeader] = correlationId;

        LogContext.PushProperty(CorrelationKey, correlationId);
        LogContext.PushProperty(IpKey, ipAddress);
        await _next(context);
    }
}
