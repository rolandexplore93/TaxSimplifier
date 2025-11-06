//using Application.Interfaces;
//using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Infrastructure;

public static class ConfigureServices
{
    // Extension method to register infrastructure services in the DI container
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        //services.AddAutoMapper(Assembly.GetExecutingAssembly());

        //if (configuration.GetValue<bool>("UseInMemoryDatabase"))
        //{
        //    services.AddDbContext<ApplicationDbContext>(options => { options.UseInMemoryDatabase("fmt_db"); });
        //}
        //else
        //{
        //    services.AddDbContext<ApplicationDbContext>(
        //        options =>
        //        {
        //            //options.UseTriggers(trigOptions => trigOptions.AddTrigger<SoftDeleteTrigger>());
        //            options.UseSqlServer(
        //                configuration.GetValue<bool>("UseLocalDatabaseServer")
        //                    ? configuration.GetConnectionString("LocalConnection")
        //                    : configuration.GetConnectionString("DefaultConnection")
        //            );
        //        },
        //        ServiceLifetime.Transient
        //    );
        //}

        //services.AddUserIdentityServer();
        services.AddRepositories();
        //services.AddServices();
        //services.AddAppSettings();

        return services;
    }

    private static void AddRepositories(this IServiceCollection services)
    {
        //services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        //services.AddTransient<IUnitOfWork, UnitOfWork>();
    }
}
