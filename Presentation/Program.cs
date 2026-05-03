using Application;
using Application.Settings;
using Infrastructure;
using Microsoft.EntityFrameworkCore;
using Presentation.DTO.Common.Responses.Validation;
using Presentation.Filters;
using Presentation.Helpers;
using Presentation.Middlewares;
using Presentation.Middlewares.RateLimitingOptions;
using Serilog;
using Serilog.Debugging;
using System.Reflection;

namespace Presentation;

public class Program
{
    public static async Task Main(string[] args)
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

            // CORS Configuration for HttpOnly Cookie Support
            var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowFileMyTax", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                    .AllowCredentials()  // Required for HttpOnly cookies
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .SetPreflightMaxAge(TimeSpan.FromMinutes(20))
                    //.SetIsOriginAllowedToAllowWildcardSubdomains()
                    //.WithExposedHeaders("X-Total-Count")
                    ;
                });
            });

            builder.Services
                .Configure<AdminSettings>(builder.Configuration.GetSection("AdminSettings"))
                .AddDevAuthBypass(builder.Configuration) // Dev-only: bypasses auth when enabled in appsettings
                .AddMemoryCache()
                .AddSingleton(new FixedWindowRateLimitOptions
                {
                    MaxRequests = 5,
                    WindowMinutes = 1,
                    ProtectedPaths = RateLimitedEndpoints.All
                })
                .AddControllers(options => { options.Filters.Add<ExceptionFilter>(); })
                .AddJsonOptions(options =>
                {
                    // Configure JSON serialization to use string values for enums
                    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
                })
                .ConfigureApiBehaviorOptions(options =>
                {
                    // DISABLE automatic ModelState validation
                    // This allows FluentValidation to handle all validation errors
                    // Data Annotations are kept for Swagger documentation only
                    //options.InvalidModelStateResponseFactory = actionContext => new BadRequestObjectResult(actionContext.ModelState);
                    options.SuppressModelStateInvalidFilter = true;
                });

            // Register Payment Configuration Validator
            builder.Services.AddSingleton<PaymentConfigurationValidator>();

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

                // Use string values for enums in Swagger UI
                options.UseInlineDefinitionsForEnums();

                // JWT Bearer authentication configuration for Swagger
                options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                    Description = "JWT Authorization header using Bearer scheme. Paste ONLY the JWT token here (Swagger adds 'Bearer' automatically)."
                });

                // X-Api-Key header for frontend API key validation
                options.AddSecurityDefinition("ApiKey", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Name = "X-Api-Key",
                    Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
                    In = Microsoft.OpenApi.Models.ParameterLocation.Header,
                    Description = "Frontend API key. Enter the key value."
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
                    },
                    {
                        new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                        {
                            Reference = new Microsoft.OpenApi.Models.OpenApiReference
                            {
                                Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                                Id = "ApiKey"
                            }
                        },
                        Array.Empty<string>()
                    }
                });

                var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
            });

            builder.Host.UseSerilog();

            var app = builder.Build();

            // Validate Payment Configuration at Startup
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var paymentValidator = services.GetRequiredService<PaymentConfigurationValidator>();
                    paymentValidator.Validate();
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogCritical(ex, "Payment configuration validation failed! Application cannot start.");
                    throw;
                }
            }

            // DATABASE INITIALIZATION: Run migrations and seeding on startup
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                var logger = services.GetRequiredService<ILogger<Program>>();
                var configuration = services.GetRequiredService<IConfiguration>();

                try
                {
                    // Get database settings
                    var autoMigrate = configuration.GetValue<bool>("DatabaseSettings:AutoMigrateOnStartup", true);
                    var seedData = configuration.GetValue<bool>("DatabaseSettings:SeedDataOnStartup", true);

                    if (autoMigrate)
                    {
                        logger.LogInformation(app.Environment.IsProduction() ? "Starting database migration check in Production environment." : "Starting database migration check in Development environment.");

                        // Get DbContext
                        var dbContext = services.GetRequiredService<Infrastructure.Persistence.ApplicationDbContext>();

                        // Check if database exists
                        var canConnect = await dbContext.Database.CanConnectAsync();
                        if (!canConnect)
                        {
                            logger.LogWarning("Database does not exist or cannot connect. Creating database...");
                        }

                        // Get pending migrations
                        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync();

                        if (pendingMigrations.Any())
                        {
                            logger.LogWarning("Found {Count} pending migrations. Applying migrations...", pendingMigrations.Count());

                            foreach (var migration in pendingMigrations)
                            {
                                logger.LogInformation("  - {Migration}", migration);
                            }

                            await dbContext.Database.MigrateAsync(); // Apply migrations
                            logger.LogInformation("Database migrations applied successfully!");
                        }
                    }
                    else
                    {
                        logger.LogInformation("Auto-migration is disabled in configuration.");
                    }

                    if (seedData)
                    {
                        var seedingService = services.GetRequiredService<Application.Interfaces.IDataSeedingService>();
                        await seedingService.SeedAdminRoleAndUserAsync();

                        var seedFMTClassData = configuration.GetValue<bool>("DatabaseSettings:SeedFMTClassDataOnStartup", false);
                        if (seedFMTClassData)
                        {
                            await seedingService.SeedFMTClassDataAsync();
                        }

                        var seedParameters = configuration.GetValue<bool>("DatabaseSettings:SeedParametersOnStartup", false);
                        if (seedParameters)
                        {
                            await seedingService.SeedSystemParametersAsync();
                        }
                    }
                    else
                    {
                        logger.LogInformation("Data seeding is disabled in configuration.");
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred during database initialization");
                    logger.LogError("Error Type: {Type}", ex.GetType().Name);
                    logger.LogError("Error Message: {Message}", ex.Message);

                    if (ex.InnerException != null)
                    {
                        logger.LogError("Inner Exception: {InnerMessage}", ex.InnerException.Message);
                    }

                    // Don't throw - let app start even if migration/seeding fails
                    // This prevents complete app failure, but log the error prominently
                    logger.LogCritical("Application starting with database initialization errors. Please check logs!");
                }
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment() || app.Environment.IsStaging() || app.Environment.IsProduction())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            Log.Information("Starting Application");

            app.UseHttpsRedirection();

            // Add Security Headers (first, before everything)
            //app.UseMiddleware<SecurityHeadersMiddleware>();

            // Server-side API key validation (blocks requests without valid X-Api-Key)
            app.UseMiddleware<OriginValidationMiddleware>();

            app.UseCors("AllowFileMyTax");

            // Add Input Sanitization Middleware (before authentication)
            //app.UseMiddleware<InputSanitizationMiddleware>();

            // Resolve client IP before anything else that depends on it
            app.UseMiddleware<IpAddressMiddleware>();

            // Rate limit early to block abuse before authentication consumes server resources
            app.UseMiddleware<FixedWindowRateLimitingMiddleware>();

            app.UseAuthentication();
            //app.UseDevAuthBypass(); // Dev-only: bypasses auth when enabled in appsettings. Ensure to comment out before deploying to production!
            app.UseAuthorization();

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
