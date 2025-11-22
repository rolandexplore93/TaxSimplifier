namespace Application.Services.Identity;

public interface IUserIpAccessor
{
    string? GetUserIp();
}
