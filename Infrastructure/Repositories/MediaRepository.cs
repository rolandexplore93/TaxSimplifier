using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class MediaRepository : RepositoryCrud<Media, Guid>, IMediaRepository
{
    public MediaRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<Media>> GetByBookkeepingIdAsync(Guid bookkeepingId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.BookkeepingId == bookkeepingId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<Media?> GetByCloudPublicIdAsync(string publicId)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CloudPublicId == publicId);
    }
}
