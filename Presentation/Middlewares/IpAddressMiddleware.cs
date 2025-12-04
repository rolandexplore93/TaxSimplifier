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

        // Check for X-Forwarded-For header if ip address is behind proxy
        if (context.Request.Headers.ContainsKey("X-Forwarded-For"))
        {
            ipAddress = context.Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? ipAddress;
        }
        context.Items[IpKey] = ipAddress;
        context.Items[CorrelationKey] = correlationId;
        context.Response.Headers[CorrelationIdHeader] = correlationId;

        LogContext.PushProperty(CorrelationKey, correlationId);
        LogContext.PushProperty(IpKey, ipAddress);
        await _next(context);
    }
}
