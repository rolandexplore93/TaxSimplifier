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
}