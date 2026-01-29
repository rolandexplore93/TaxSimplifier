using Application.Settings;
using Presentation.Middlewares;

namespace Presentation;

public static class ConfigureServices
{
    /// <summary>
    /// Registers DevAuthBypass settings from configuration.
    /// </summary>
    public static IServiceCollection AddDevAuthBypass(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DevAuthBypassSettings>(configuration.GetSection("DevAuthBypassSettings"));
        return services;
    }

    /// <summary>
    /// Adds DevAuthBypass middleware to the pipeline.
    /// Must be called AFTER UseAuthentication() and BEFORE UseAuthorization().
    /// Only active when DevAuthBypassSettings.Enabled = true in appsettings.
    /// </summary>
    public static IApplicationBuilder UseDevAuthBypass(this IApplicationBuilder app)
    {
        return app.UseMiddleware<DevAuthBypassMiddleware>();
    }
}
