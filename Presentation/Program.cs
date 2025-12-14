using Application;
using Application.Settings;
using Infrastructure;
using Presentation.DTO.Common.Responses.Validation;
using Presentation.Filters;
using Presentation.Middlewares;
using Presentation.Middlewares.RateLimitingOptions;
using Serilog;
using Serilog.Debugging;
using System.Reflection;

namespace Presentation;

public class Program
{
    public static void Main(string[] args)
    {
        try
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Configuration
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables();

            SelfLog.Enable(msg => Console.WriteLine($"SERILOG DEBUG: {msg}"));
            Log.Logger = new LoggerConfiguration()
                .ReadFrom.Configuration(builder.Configuration)
                .Enrich.FromLogContext()
                .CreateLogger();

            builder.Services
                .AddApplication()
                .AddApplicationAutomapper(new[]
                {
                    Assembly.GetExecutingAssembly(),
                    Assembly.GetAssembly(typeof(Infrastructure.ConfigureServices))!
                });

            builder.Services.AddInfrastructure(builder.Configuration);

            builder.Services
                .Configure<AdminSettings>(builder.Configuration.GetSection("AdminSettings"))
                .AddMemoryCache()
                .AddSingleton(new FixedWindowRateLimitOptions
                {
                    MaxRequests = 5,
                    WindowMinutes = 1,
                    ProtectedPaths = RateLimitedEndpoints.All
                })
                .AddControllers(options => { options.Filters.Add<ExceptionFilter>(); })
                .ConfigureApiBehaviorOptions(options =>
                {
                    options.InvalidModelStateResponseFactory = 
                        actionContext => new BadRequestObjectResult(actionContext.ModelState);
                });

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
                {
                    Title = "FileMyTax API",
                    Version = "v1",
                    Description = "FileMyTax Management API"
                });

                // JWT Bearer authentication configuration for Swagger
                options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                    Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token."
                });

                options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
                {
                    {
                        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                        {
                            Reference = new Microsoft.OpenApi.Models.OpenApiReference
                            {
                                Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            builder.Host.UseSerilog();

            var app = builder.Build();

            // Seed admin role and user on startup
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var logger = services.GetRequiredService<ILogger<Program>>();

                try
                {
                    var seedingService = services.GetRequiredService<Application.Interfaces.IDataSeedingService>();
                    //seedingService.SeedAdminRoleAndUserAsync().GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred during database seeding");
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            Log.Information("Starting Application");

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseMiddleware<IpAddressMiddleware>();
            app.UseMiddleware<FixedWindowRateLimitingMiddleware>();

            app.MapControllers();

            Log.Information("Application started successfully");
            app.Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application terminated unexpectedly");
        }
        finally
        {
            Log.Information("Shutting down application");
            Log.CloseAndFlush();
            System.Threading.Thread.Sleep(1000);
        }
    }
}
