using Domain.Entities;

namespace Application.Interfaces;

public interface IRefreshTokenRepository : IRepositoryCrud<RefreshToken, Guid>
{
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task<IEnumerable<RefreshToken>> GetActiveTokensByUserIdAsync(Guid userId);
    Task RevokeAllUserTokensAsync(Guid userId, string ipAddress, string reason);
}
