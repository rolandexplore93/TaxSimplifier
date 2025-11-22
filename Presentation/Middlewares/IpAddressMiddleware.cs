namespace Presentation.Middlewares;

public class IpAddressMiddleware(RequestDelegate _next)
{
    //private readonly RequestDelegate _next;

    //public IpAddressMiddleware(RequestDelegate next)
    //{
    //    _next = next;
    //}

    public async Task InvokeAsync(HttpContext context)
    {
        var ipAddress = context.Connection.RemoteIpAddress?.ToString();

        // Check for X-Forwarded-For header if behind proxy
        if (context.Request.Headers.ContainsKey("X-Forwarded-For"))
        {
            ipAddress = context.Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? ipAddress;
        }

        context.Items["UserIP"] = ipAddress;
        await _next(context);
    }
}
