namespace Presentation.DTO.Auth;

/// <summary>
/// Login response DTO (without refresh token - it's in HttpOnly cookie)
/// </summary>
public class LoginResultDto
{
    public bool Success { get; set; }
    public Guid UserId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public string? FromPath { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = new List<string>();
}

/// <summary>
/// Refresh token response DTO (without refresh token - it's in HttpOnly cookie)
/// </summary>
public class RefreshTokenResultDto
{
    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public bool Success { get; set; }
}

/// <summary>
/// Email confirmation response DTO (with auto-login tokens)
/// </summary>
public class ConfirmEmailResultDto
{
    public bool Success { get; set; }
    public Guid UserId { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    // Auto-login tokens
    public string AccessToken { get; set; }
    public DateTime AccessTokenExpiration { get; set; }
    public string? FromPath { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = new List<string>();

}
