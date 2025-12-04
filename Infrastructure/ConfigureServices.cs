using Application.Common.Logging;
using Application.Interfaces;
using Application.Services.Identity;
using Infrastructure.Logging;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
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

        services.AddSingleton<ILoggerManager, LoggerManager>();
        services.AddUserIdentityServer();
        services.AddHttpContextAccessor();
        services.AddRepositories();

        return services;
    }

    private static void AddUserIdentityServer(this IServiceCollection services)
    {
        services.AddDefaultIdentity<ApplicationIdentityUser>(options =>
        {
            options.Password.RequiredLength = 6;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();
    }
    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserIpAccessor, UserIpAccessor>();
        //services.AddTransient<IUnitOfWork, UnitOfWork>();
    }

}
