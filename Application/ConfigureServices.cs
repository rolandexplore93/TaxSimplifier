//using Application.Common.Mappings;
using Application.Behaviors;
using Authorization.Behaviors;
using Authorization.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Application;

public static class ConfigureServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services
            .AddMediatR(config =>
            {
                config.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
                
                // Add Validation Pipeline Behavior (runs BEFORE handlers)
                config.AddOpenBehavior(typeof(ValidationBehavior<,>));

                // Add Authorization Pipeline Behavior (runs AFTER validation)
                config.AddOpenBehavior(typeof(AuthorizationBehavior<,>));
            });

        // Register all FluentValidation validators from Application assembly
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        // Register Authorization Service
        services.AddScoped<IAuthorizationService, AuthorizationService>();

        return services;
    }

    public static void AddApplicationAutomapper(this IServiceCollection services, Assembly[] assemblies)
    {
        //services.AddAutoMapper(config => config.AddProfile(new MappingProfiles(assemblies)));
    }
}
