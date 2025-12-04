using Application;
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
            builder.Services.AddSwaggerGen();

            builder.Host.UseSerilog();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            Log.Information("Starting Application");

            app.UseHttpsRedirection();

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
