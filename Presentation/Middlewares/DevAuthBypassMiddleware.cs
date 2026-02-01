using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace Presentation.Middlewares;

/// <summary>
/// Development-only middleware that bypasses authentication by injecting a fake authenticated user.
/// Only requires UserId - fetches all other details (Email, Roles) from the database.
/// WARNING: This should NEVER be enabled in Production.
/// </summary>
public class DevAuthBypassMiddleware
{
    private readonly RequestDelegate _next;
    private readonly DevAuthBypassSettings _settings;
    private readonly ILogger<DevAuthBypassMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public DevAuthBypassMiddleware(
        RequestDelegate next,
        IOptions<DevAuthBypassSettings> settings,
        ILogger<DevAuthBypassMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _settings = settings.Value;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context, IUserIdentityService userIdentityService)
    {
        if (_environment.IsProduction())
        {
            _logger.LogWarning("Skipping DevAuthBypassMiddleware in Production.");
            //await _next(context);
            //return;
        }
        else
        {
            if (!_settings.Enabled)
            {
                await _next(context);
                return;
            }
            if (context.User.Identity?.IsAuthenticated == true)
            {
                await _next(context);
                return;
            }
            if (_settings.UserId == Guid.Empty)
            {
                _logger.LogWarning("DevAuthBypass: UserId is not configured. Skipping bypass.");
                await _next(context);
                return;
            }

            var user = await userIdentityService.GetUserByIdAsync(_settings.UserId);
            if (user == null)
            {
                _logger.LogWarning("DevAuthBypass: User {UserId} not found in database. Skipping bypass.", _settings.UserId);
                await _next(context);
                return;
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.GivenName, user.FirstName),
                new(ClaimTypes.Surname, user.LastName),
                new("uid", user.UserId.ToString())
            };

            foreach (var role in user.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var identity = new ClaimsIdentity(claims, "DevBypass");
            var principal = new ClaimsPrincipal(identity);

            context.User = principal;

            _logger.LogDebug(
                "DevAuthBypass: Authenticated as {Email} ({UserId}) with roles [{Roles}]",
                user.Email,
                user.UserId,
                string.Join(", ", user.Roles));

            await _next(context);
        }
    }
}
