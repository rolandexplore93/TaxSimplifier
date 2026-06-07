using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Infrastructure.Identity;
using Infrastructure.Logging;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Infrastructure.Services.CloudStorage;
using Infrastructure.Services.Email;
using Infrastructure.Services.PaymentProviders;
using Infrastructure.Services.ReceiptScanner;
using Infrastructure.Services.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Resend;
using System.Reflection;
using System.Text;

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
                            : configuration.GetConnectionString("FMT"),
                        sqlServerOptions => sqlServerOptions.EnableRetryOnFailure(
                            maxRetryCount: 5,
                            maxRetryDelay: TimeSpan.FromSeconds(30),
                            errorNumbersToAdd: null)
                    );
                },
                ServiceLifetime.Transient
            );
        }

        services.Configure<JwtSettings>(configuration.GetSection("JwtSettings"));
        services.Configure<AppSettings>(configuration.GetSection("AppSettings"));
        services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));
        services.Configure<AdminSettings>(configuration.GetSection("AdminSettings"));
        services.Configure<PaymentSettings>(configuration.GetSection("PaymentSettings"));
        services.Configure<CloudStorageSettings>(configuration.GetSection("CloudStorageSettings"));
        services.Configure<ReferralSettings>(configuration.GetSection("ReferralSettings"));
        services.Configure<ReceiptScannerSettings>(configuration.GetSection("ReceiptScannerSettings"));
        services.Configure<GoogleSheetsSettings>(configuration.GetSection("GoogleSheets"));

        services.AddHttpClient<IGoogleSheetService, GoogleSheetService>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false
            });

        // Email Provider Registration
        var emailSettings = configuration.GetSection("EmailSettings").Get<EmailSettings>();
        var appSettings = configuration.GetSection("AppSettings").Get<AppSettings>();

        if (emailSettings?.Provider == EmailProvider.Resend)
        {
            var resendApiKey = appSettings?.ResendApiKey ?? Environment.GetEnvironmentVariable("RESEND_API_KEY");

            if (string.IsNullOrEmpty(resendApiKey))
                throw new InvalidOperationException("Resend API key is required.");

            services.AddOptions<ResendClientOptions>().Configure(o => o.ApiToken = resendApiKey);
            services.AddHttpClient<IResend, ResendClient>();
            services.AddScoped<IEmailProvider, ResendEmailProvider>();
        }
        else if (emailSettings?.Provider == EmailProvider.SendGrid)
        {
            if (string.IsNullOrEmpty(emailSettings.SendGridApiKey))
                throw new InvalidOperationException("SendGrid API key is required.");
            services.AddScoped<IEmailProvider, SendGridEmailProvider>();
        }
        else
        {
            throw new InvalidOperationException("No email provider configured.");
        }

        // Email Template Service
        services.AddSingleton<IEmailTemplateService, EmailTemplateService>();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            var jwtSettings = configuration.GetSection("JwtSettings").Get<JwtSettings>();
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
                ClockSkew = TimeSpan.Zero
            };

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    // Read access token from HttpOnly cookie instead of Authorization header
                    var token = context.Request.Cookies["FMTaccessToken"];
                    if (!string.IsNullOrEmpty(token))
                        context.Token = token;
                    return Task.CompletedTask;
                },
                OnTokenValidated = context =>
                {
                    var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("JwtTokenValidation");
                    var blacklistService = context.HttpContext.RequestServices.GetRequiredService<ITokenBlacklistService>();
                    var jti = context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;
                    var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    var currentIp = context.HttpContext.Items["UserIP"]?.ToString();

                    // Check if token has been blacklisted (logout or IP mismatch)
                    if (jti != null && blacklistService.IsBlacklisted(jti))
                    {
                        logger.LogWarning("Rejected blacklisted token. UserId: {UserId}, IP: {IP}, Path: {Path}", userId, currentIp, context.HttpContext.Request.Path);
                        //logger.LogWarning("Rejected blacklisted token. UserId: {UserId}, JTI: {Jti}, IP: {IP}, Path: {Path}", userId, jti, currentIp, context.HttpContext.Request.Path);
                        context.Fail("Token has been revoked");
                        return Task.CompletedTask;
                    }

                    // Validate IP binding — reject if token is used from a different IP
                    var tokenIp = context.Principal?.FindFirst("client_ip")?.Value;
                    if (tokenIp != null)
                    {
                        if (currentIp != null && tokenIp != currentIp)
                        {
                            logger.LogWarning("IP mismatch detected. UserId: {UserId}, TokenIP: {TokenIP}, RequestIP: {RequestIP}, Path: {Path}", userId, tokenIp, currentIp, context.HttpContext.Request.Path);
                            context.Fail("Token used from unauthorized IP address");
                            return Task.CompletedTask;
                        }
                    }

                    return Task.CompletedTask;
                }
            };
        });

        services.AddSingleton<ILoggerManager, LoggerManager>();
        services.AddSingleton<IFileEncryptionService, AesFileEncryptionService>();
        services.AddSingleton<ITokenBlacklistService, TokenBlacklistService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IUserIdentityService, IdentityService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ITwoFactorService, TwoFactorService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<Authorization.Behaviors.ICurrentUserService, CurrentUserService>();
        services.AddScoped<IDataSeedingService, DataSeedingService>();
        services.AddScoped<IRoleManagementService, RoleManagementService>();
        services.AddScoped<IUserIdEncryptionService, UserIdEncryptionService>();
        services.AddScoped<IReferralService, ReferralService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<ICloudStorageService>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<CloudStorageSettings>>();
            var logger = sp.GetRequiredService<ILoggerManager>();

            return settings.Value.Provider switch
            {
                "GoogleCloudStorage" => new GoogleCloudStorageService(settings, logger),
                _ => new CloudinaryService(settings, logger)
            };
        });
        services.AddScoped<IPaymentFulfillmentService, PaymentFulfillmentService>();
        services.AddScoped<IPaymentCalculationService, PaymentCalculationService>();
        services.AddScoped<IExchangeRateService, ExchangeRateService>();
        services.AddScoped<IExecutionStrategyTransactionService, ExecutionStrategyTransactionService>();

        services.AddScoped<PaystackService>();
        services.AddScoped<FlutterwaveService>();
        services.AddScoped<IPaymentProviderFactory, PaymentProviderFactory>();

        services.AddScoped<OpenAIReceiptScannerService>();
        services.AddScoped<GoogleVisionReceiptScannerService>();
        services.AddScoped<IReceiptScannerFactory, ReceiptScannerFactory>();
        services.AddScoped<IBookkeepingEntitlementService, BookkeepingEntitlementService>();
        services.AddScoped<IBankStatementEntitlementService, BankStatementEntitlementService>();
        services.AddScoped<IImagePreprocessingService, ImagePreprocessingService>();
        services.AddScoped<IReceiptValidationService, ReceiptValidationService>();

        services.AddHttpClient("Paystack");
        services.AddHttpClient("Flutterwave");
        services.AddHttpClient("OpenAI");

        services.AddUserIdentityServer();
        services.AddHttpContextAccessor();
        services.AddRepositories();

        return services;
    }

    private static void AddServices(this IServiceCollection services)
    {
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IUserIdentityService, IdentityService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ITwoFactorService, TwoFactorService>();
        services.AddScoped<IAuditService, AuditService>();
    }
    private static void AddUserIdentityServer(this IServiceCollection services)
    {
        services.AddDefaultIdentity<ApplicationIdentityUser>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireDigit = true;
            options.SignIn.RequireConfirmedEmail = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

            // Configure token providers
            options.Tokens.EmailConfirmationTokenProvider = "EmailConfirmationTokenProvider";
            options.Tokens.PasswordResetTokenProvider = "PasswordResetTokenProvider";
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders()
        .AddTokenProvider<EmailConfirmationTokenProvider<ApplicationIdentityUser>>("EmailConfirmationTokenProvider")
        .AddTokenProvider<PasswordResetTokenProvider<ApplicationIdentityUser>>("PasswordResetTokenProvider")
        .AddTokenProvider<TwoFactorTokenProvider<ApplicationIdentityUser>>("TwoFactorTokenProvider")
        .AddSignInManager<SignInManager<ApplicationIdentityUser>>();

        // Configure custom token provider options
        services.Configure<EmailConfirmationTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromHours(24);
        });

        services.Configure<PasswordResetTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromHours(1);
        });

        services.Configure<TwoFactorTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromMinutes(10);
        });
    }


    private static void AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IWaitlistRepository, WaitlistRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUserRepository, UserRepository>();

        // Referral System Repositories
        services.AddScoped<IReferralCodeRepository, ReferralCodeRepository>();
        services.AddScoped<IReferralRewardTierRepository, ReferralRewardTierRepository>();
        services.AddScoped<IReferralTrackingRepository, ReferralTrackingRepository>();
        services.AddScoped<IReferralAccountRepository, ReferralAccountRepository>();
        services.AddScoped<IBankAccountRepository, BankAccountRepository>();
        services.AddScoped<IReferralWithdrawalRepository, ReferralWithdrawalRepository>();
        services.AddScoped<ITaxCategoryRepository, TaxCategoryRepository>();
        services.AddScoped<IFMTClassRepository, FMTClassRepository>();

        // Payment & Subscription Repositories
        services.AddScoped<IServiceIntentRepository, ServiceIntentRepository>();
        services.AddScoped<IPaymentSessionRepository, PaymentSessionRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<ISubscriptionBillingRepository, SubscriptionBillingRepository>();
        services.AddScoped<ITaxFilingCaseRepository, TaxFilingCaseRepository>();
        services.AddScoped<ITaxFilingProfileDataRepository, TaxFilingProfileDataRepository>();
        services.AddScoped<IFeatureEntitlementRepository, FeatureEntitlementRepository>();

        // Bookkeeping & Media Repositories
        services.AddScoped<IBookkeepingRepository, BookkeepingRepository>();
        services.AddScoped<IBookkeepingItemRepository, BookkeepingItemRepository>();
        services.AddScoped<IMediaRepository, MediaRepository>();
        services.AddScoped<IBankStatementRepository, BankStatementRepository>();
        services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();
        services.AddScoped<ICouponCodeRepository, CouponCodeRepository>();
        services.AddScoped<IVATRemittanceRepository, VATRemittanceRepository>();
        services.AddScoped<IParameterRepository, ParameterRepository>();
        services.AddScoped<ITestDataCleanupService, TestDataCleanupService>();
    }
}
