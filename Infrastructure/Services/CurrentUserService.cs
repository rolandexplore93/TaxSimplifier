using Authorization.Behaviors;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<UserContext?> GetCurrentUserContextAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext?.User?.Identity?.IsAuthenticated != true)
        {
            return Task.FromResult<UserContext?>(null);
        }

        var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = httpContext.User.FindFirst(ClaimTypes.Email)?.Value;
        var roles = httpContext.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();

        var userContext = new UserContext
        {
            UserId = string.IsNullOrEmpty(userId) ? null : Guid.Parse(userId),
            Email = email,
            Roles = roles,
            IpAddress = ipAddress
        };

        return Task.FromResult<UserContext?>(userContext);
    }
}
