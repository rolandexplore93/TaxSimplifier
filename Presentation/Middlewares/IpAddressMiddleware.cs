using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace Presentation.Middlewares;

public class IpAddressMiddleware(RequestDelegate _next, ILogger<IpAddressMiddleware> _logger)
{
    private const string CorrelationIdHeader = "X-Correlation-ID";
    private const string IpKey = "UserIP";
    private const string CorrelationKey = "CorrelationID";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.NewGuid().ToString();
        var remoteIpAddress = context.Connection.RemoteIpAddress?.ToString();
        var rawForwardedFor = context.Request.Headers["X-Forwarded-For"].ToString();
        var clientIpHeader = context.Request.Headers["X-Client-IP"].ToString();

        string? ipAddress;

        if (!string.IsNullOrEmpty(clientIpHeader))
        {
            // Highest priority: real browser IP forwarded by Next.js
            ipAddress = clientIpHeader.Trim();
            //_logger.LogInformation(
            //    "[IpMiddleware] Path: {Path} | ClientIP XCI: {ClientIp} | RemoteIpAddress (proxy): {RemoteIp}",
            //    context.Request.Path, ipAddress, remoteIpAddress);
        }
        else if (!string.IsNullOrEmpty(rawForwardedFor))
        {
            // Fallback: first entry of X-Forwarded-For
            ipAddress = rawForwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)[0];
            //_logger.LogInformation(
            //    "[IpMiddleware] Path: {Path} | ClientIP XFF: {ClientIp} | RemoteIpAddress: {RemoteIp}",
            //    context.Request.Path, ipAddress, remoteIpAddress);
        }
        else
        {
            // Last resort: RemoteIpAddress (will be proxy/Vercel IP in production)
            ipAddress = remoteIpAddress;
            _logger.LogWarning(
                "[IpMiddleware] Path: {Path} | Fall back to RemoteIpAddress: {RemoteIp}.",
                context.Request.Path, remoteIpAddress);
        }

        //foreach (var header in context.Request.Headers)
        //    _logger.LogWarning("[IpMiddleware] Header: {Key} = {Value}", header.Key, header.Value.ToString());

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            foreach (var header in context.Request.Headers)
                _logger.LogWarning("[IpMiddleware] Header: {Key} = {Value}", header.Key, header.Value.ToString());
        }

        context.Items[IpKey] = ipAddress;
        context.Items[CorrelationKey] = correlationId;
        context.Response.Headers[CorrelationIdHeader] = correlationId;

        LogContext.PushProperty(CorrelationKey, correlationId);
        LogContext.PushProperty(IpKey, ipAddress);
        await _next(context);
    }
}