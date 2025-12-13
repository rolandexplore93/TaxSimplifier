using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using System.Reflection;
using Application.Common.Mappings;
using Authorization.Behaviors;
using Authorization.Services;

namespace Application;

public static class ConfigureServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services
            .AddMediatR(config =>
            {
                config.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
                
                // Add Authorization Pipeline Behavior
                config.AddOpenBehavior(typeof(AuthorizationBehavior<,>));
            });

        // Register Authorization Service
        services.AddScoped<IAuthorizationService, AuthorizationService>();

        return services;
    }

    public static void AddApplicationAutomapper(this IServiceCollection services, Assembly[] assemblies)
    {
        services.AddAutoMapper(config => config.AddProfile(new MappingProfiles(assemblies)));
    }
}
