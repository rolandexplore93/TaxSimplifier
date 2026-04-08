using System.Security.Claims;

namespace Application.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles, string? ipAddress = null);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    Task<string> CreateRefreshTokenAsync(Guid userId, string ipAddress);
    //Task<(string accessToken, string refreshToken)> RefreshTokenAsync(string refreshToken, string ipAddress);
    Task<Guid> RevokeTokenAsync(string token, string ipAddress, string reason);
    Task<bool> ValidateRefreshTokenAsync(string token);
}
