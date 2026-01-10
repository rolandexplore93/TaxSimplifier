using Domain.Entities;

namespace Application.Interfaces;

public interface IBookkeepingItemRepository : IRepositoryCrud<BookkeepingItem, Guid>
{
    Task<IEnumerable<BookkeepingItem>> GetByBookkeepingIdAsync(Guid bookkeepingId, CancellationToken cancellationToken = default);
    Task<int> CountDeductibleItemsAsync(Guid bookkeepingId, CancellationToken cancellationToken = default);
    Task DeleteByBookkeepingIdAsync(Guid bookkeepingId, CancellationToken cancellationToken = default);
}
