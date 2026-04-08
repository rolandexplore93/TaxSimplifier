using Application.Interfaces;
using Application.Settings;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Infrastructure.Services;

public class TokenService : ITokenService
{
    private readonly JwtSettings _jwtSettings;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly UserManager<ApplicationIdentityUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;

    public TokenService(IOptions<JwtSettings> jwtSettings, IRefreshTokenRepository refreshTokenRepository,
        UserManager<ApplicationIdentityUser> userManager, RoleManager<IdentityRole<Guid>> roleManager)
    {
        _jwtSettings = jwtSettings.Value;
        _refreshTokenRepository = refreshTokenRepository;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public string GenerateAccessToken(Guid userId, string email, IEnumerable<string> roles, string? ipAddress = null)
    {
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(JwtRegisteredClaimNames.Jti, UUID.CreateVersion7().ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        };

        // Add roles as claims
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        // Bind token to the client's IP address
        if (!string.IsNullOrEmpty(ipAddress))
        {
            claims.Add(new Claim("client_ip", ipAddress));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    public ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidAudience = _jwtSettings.Audience,
            ValidateIssuer = true,
            ValidIssuer = _jwtSettings.Issuer,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret)),
            ValidateLifetime = false // Don't validate lifetime for expired tokens
        };

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out var securityToken);

            if (securityToken is not JwtSecurityToken jwtSecurityToken ||
            !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                return null;
            }

            return principal;
        }
        catch
        {
            return null;
        }
    }

    public async Task<string> CreateRefreshTokenAsync(Guid userId, string ipAddress)
    {
        var refreshToken = new RefreshToken
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            Token = GenerateRefreshToken(),
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            CreatedAt = DateTime.UtcNow,
            CreatedByIp = ipAddress
        };

        // revoke existing active tokens for this user (use repository method that returns tracked entities)
        var existingTokens = await _refreshTokenRepository.GetActiveTokensByUserIdAsync(userId);
        await RevokeTokensTrackedEntitiesAsync(existingTokens, refreshToken.Token, ipAddress);

        await _refreshTokenRepository.CreateAsync(refreshToken);
        return refreshToken.Token;
    }

    // 15/01/2026 : Disabled RefreshTokenAsync method to avoid issues with tracking entities in EF Core.
    //public async Task<(string accessToken, string refreshToken)> RefreshTokenAsync(string refreshToken, string ipAddress)
    //{
    //    var token = await _refreshTokenRepository.GetByTokenAsync(refreshToken);

    //    if (token == null || !token.IsActive)
    //    {
    //        throw new UnauthorizedAccessException("Invalid or expired token");
    //    }

    //    var user = await _userManager.FindByIdAsync(token.UserId.ToString());
    //    var roles = await _userManager.GetRolesAsync(user);

    //    var newRefreshToken = new RefreshToken
    //    {
    //        Id = UUID.CreateVersion7(),
    //        UserId = token.UserId,
    //        Token = GenerateRefreshToken(),
    //        ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
    //        CreatedAt = DateTime.UtcNow,
    //        CreatedByIp = ipAddress
    //    };

    //    await RevokeTokensAsync(new List<RefreshToken> { token }, newRefreshToken.Token, ipAddress);
    //    await _refreshTokenRepository.CreateAsync(newRefreshToken);
    //    var accessToken = GenerateAccessToken(token.UserId, user.Email, roles);

    //    return (accessToken, newRefreshToken.Token);
    //}

    //private async Task RevokeTokensAsync(IEnumerable<RefreshToken> existingTokens, string newToken, string ipAddress)
    //{
    //    List<RefreshToken> tokensToRevoke = new List<RefreshToken>();
    //    foreach (var existingToken in existingTokens)
    //    {
    //        if (existingToken.RevokedAt == null)
    //        {
    //            existingToken.RevokedAt = DateTime.UtcNow;
    //            existingToken.RevokedByIp = ipAddress;
    //            existingToken.ReplacedByToken = newToken;
    //            tokensToRevoke.Add(existingToken);
    //        }
    //    }

    //    if (tokensToRevoke.Count == 1) await _refreshTokenRepository.UpdateAsync(tokensToRevoke.FirstOrDefault());
    //    else if (tokensToRevoke.Count > 1) await _refreshTokenRepository.UpdateBulkAsync(tokensToRevoke);
    //}

    private async Task RevokeTokensTrackedEntitiesAsync(IEnumerable<RefreshToken> existingTokens, string newToken, string ipAddress)
    {
        List<RefreshToken> tokensToRevoke = new List<RefreshToken>();
        foreach (var existingToken in existingTokens)
        {
            // load tracked entity to avoid attaching duplicate instances
            var tracked = await _refreshTokenRepository.GetByIdAsync(existingToken.Id);
            if (tracked == null) continue;

            if (tracked.RevokedAt == null)
            {
                tracked.RevokedAt = DateTime.UtcNow;
                tracked.RevokedByIp = ipAddress;
                tracked.ReplacedByToken = newToken;
                tokensToRevoke.Add(tracked);
            }
        }

        if (tokensToRevoke.Count == 1) await _refreshTokenRepository.UpdateAsync(tokensToRevoke.FirstOrDefault());
        else if (tokensToRevoke.Count > 1) await _refreshTokenRepository.UpdateBulkAsync(tokensToRevoke);
    }

    public async Task<Guid> RevokeTokenAsync(string token, string ipAddress, string reason)
    {
        var refreshToken = await _refreshTokenRepository.GetByTokenAsync(token);

        if (refreshToken == null || !refreshToken.IsActive)
        {
            throw new UnauthorizedAccessException("Invalid or inactive token");
        }

        refreshToken.RevokedAt = DateTime.UtcNow;
        refreshToken.RevokedByIp = ipAddress;
        refreshToken.ReasonRevoked = reason;

        await _refreshTokenRepository.UpdateAsync(refreshToken);
        return refreshToken.UserId;
    }

    public async Task<bool> ValidateRefreshTokenAsync(string token)
    {
        var refreshToken = await _refreshTokenRepository.GetByTokenAsync(token);
        return refreshToken != null && refreshToken.IsActive;
    }
}
