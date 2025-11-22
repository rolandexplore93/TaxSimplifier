using Application.Services.Identity;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Services;

public class UserIpAccessor : IUserIpAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserIpAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }
    public string? GetUserIp()
    {
        return _httpContextAccessor.HttpContext?.Items["UserIP"]?.ToString();
    }
}
