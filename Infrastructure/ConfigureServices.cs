using Application.Interfaces;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Infrastructure;

public static class ConfigureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAutoMapper(cfg => { }, Assembly.GetExecutingAssembly());

        if (configuration.GetValue<bool>("UseInMemoryDatabaseServer"))
        {
            services.AddDbContext<ApplicationDbContext>(options => { options.UseInMemoryDatabase("fmt_db"); });
        }
        else
        {
            services.AddDbContext<ApplicationDbContext>(
                options =>
                {
                    options.UseSqlServer(
                        configuration.GetValue<bool>("UseLocalDatabaseServer")
                            ? configuration.GetConnectionString("FMT_Local")
                            : configuration.GetConnectionString("FMT")
                    );
                },
                ServiceLifetime.Transient
            );
        }

        services.AddRepositories();

        return services;
    }

    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        //services.AddTransient<IUnitOfWork, UnitOfWork>();
    }
}
