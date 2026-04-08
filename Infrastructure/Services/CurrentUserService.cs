using Authorization.Behaviors;
using Microsoft.AspNetCore.Http;
using System.IdentityModel.Tokens.Jwt;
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

        if (httpContext == null)
            return Task.FromResult<UserContext?>(null);

        var ipAddress = httpContext.Items["UserIP"]?.ToString();
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();

        if (httpContext.User?.Identity?.IsAuthenticated != true)
        {
            var anonymousContext = new UserContext
            {
                IpAddress = ipAddress,
                UserAgent = string.IsNullOrEmpty(userAgent) ? null : userAgent
            };
            return Task.FromResult<UserContext?>(anonymousContext);
        }

        var userId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var email = httpContext.User.FindFirst(ClaimTypes.Email)?.Value;
        var roles = httpContext.User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var jti = httpContext.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

        var userContext = new UserContext
        {
            UserId = string.IsNullOrEmpty(userId) ? null : Guid.Parse(userId),
            Email = email,
            Roles = roles,
            IpAddress = ipAddress,
            UserAgent = string.IsNullOrEmpty(userAgent) ? null : userAgent,
            AccessTokenJti = jti
        };

        return Task.FromResult<UserContext?>(userContext);
    }
}
