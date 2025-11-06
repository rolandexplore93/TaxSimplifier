using Microsoft.Extensions.DependencyInjection;
using FluentValidation;
using System.Reflection;
using Application.Common.Mappings;

namespace Application;

public static class ConfigureServices
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services
            .AddMediatR(config => config.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
        return services;
    }

    public static void AddApplicationAutomapper(this IServiceCollection services, Assembly[] assemblies)
    {
        services.AddAutoMapper(config => config.AddProfile(new MappingProfiles(assemblies)));
    }

}
