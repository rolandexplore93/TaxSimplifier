using System.Linq.Expressions;

namespace Application.Interfaces;

public interface IRepositoryBase
{
    Task SaveChanges();
}

public interface IRepositoryCrud<TEntity, TKey> : IRepositoryBase where TEntity : class
{
    Task<TEntity> CreateAsync(TEntity entity);
    Task<IEnumerable<TEntity>> CreateBulkAsync(IEnumerable<TEntity> entities);
    Task<IEnumerable<TEntity>> GetAllAsync(Func<TEntity, bool>? filter = default);
    Task<TEntity?> GetByIdAsync(TKey id);
    Task UpdateAsync(TEntity entity);
    Task UpdateBulkAsync(IEnumerable<TEntity> entities);
    Task DeleteAsync(TEntity entity);
    Task DeleteBulkAsync(IEnumerable<TEntity> entities);
    Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default);
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);
    Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default);
    Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);
    Task<TEntity?> SingleOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);
    Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default);

    // Batch Operations by IDs
    Task<IEnumerable<TEntity>> GetByIdsAsync(IEnumerable<TKey> ids, CancellationToken cancellationToken = default);
    Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default);
    Task DeleteByIdsAsync(IEnumerable<TKey> ids, CancellationToken cancellationToken = default);

    // Pagination Support

    /// <summary>
    /// Gets a paginated list of entities with optional filtering.
    /// This method should be used instead of GetAllAsync for large datasets.
    /// The filter is executed at the database level for optimal performance.
    /// </summary>
    /// <param name="pageNumber">The page number (1-based)</param>
    /// <param name="pageSize">The number of items per page</param>
    /// <param name="filter">Optional expression to filter entities</param>
    /// <param name="cancellationToken">Cancellation token for async operation</param>
    /// <returns>A tuple containing the page of items and the total count</returns>
    Task<(IEnumerable<TEntity> items, int totalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<TEntity, bool>>? filter = null,
        CancellationToken cancellationToken = default);
}