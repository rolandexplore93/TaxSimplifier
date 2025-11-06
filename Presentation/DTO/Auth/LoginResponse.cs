using Presentation.DTO.User;

namespace Presentation.DTO.Auth;

public class LoginResponse
{
    public string Token { get; init; }
    public DateTime TokenExpiration { get; init; }
    public UserVM User { get; init; }
}
