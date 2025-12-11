using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class RefreshTokenRepository : RepositoryCrud<RefreshToken, Guid, RefreshTokenDB>, IRefreshTokenRepository
{
    public RefreshTokenRepository(ApplicationDbContext dbContext, IMapper mapper) : base(dbContext, mapper)
    {
    }

    public async Task<RefreshToken?> GetByTokenAsync(string token)
    {
        var tokenDb = await _dbSet
           .FirstOrDefaultAsync(t => t.Token == token);

        return tokenDb == null ? null : MapToEntity(tokenDb);
    }

    public async Task<IEnumerable<RefreshToken>> GetActiveTokensByUserIdAsync(Guid userId)
    {
        var tokens = await _dbSet
             .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow)
             .ToListAsync();

        return tokens.Select(MapToEntity);
    }

    public async Task RevokeAllUserTokensAsync(Guid userId, string ipAddress, string reason)
    {
        var tokens = await _dbSet
        .Where(t => t.UserId == userId && t.RevokedAt == null)
        .ToListAsync();

        foreach (var token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
            token.RevokedByIp = ipAddress;
            token.ReasonRevoked = reason;
        }

        await _dbContext.SaveChangesAsync();
    }
}
