using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class BookkeepingItemRepository : RepositoryCrud<BookkeepingItem, Guid>, IBookkeepingItemRepository
{
    public BookkeepingItemRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IEnumerable<BookkeepingItem>> GetByBookkeepingIdAsync(Guid bookkeepingId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.BookkeepingId == bookkeepingId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountDeductibleItemsAsync(Guid bookkeepingId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .CountAsync(x => x.BookkeepingId == bookkeepingId && x.IsDeductible == true, cancellationToken);
    }

    public async Task DeleteByBookkeepingIdAsync(Guid bookkeepingId, CancellationToken cancellationToken = default)
    {
        var items = await _dbSet
            .Where(x => x.BookkeepingId == bookkeepingId)
            .ToListAsync(cancellationToken);

        if (items.Any())
        {
            _dbSet.RemoveRange(items);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
