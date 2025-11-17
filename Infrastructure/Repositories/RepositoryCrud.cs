using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public abstract class RepositoryCrud<TEntity, TModel> : RepositoryCrudBase<ApplicationDbContext, TEntity, Guid, TModel>
    where TEntity : BaseEntity<Guid>
    where TModel : class, IDatabaseModel<Guid>
{
    public RepositoryCrud(ApplicationDbContext dbContext, IMapper mapper) : base(dbContext, mapper)
    {
    }
}

public abstract class RepositoryCrudBase<TContext, TEntity, TKey, TModel> : RepositoryBase<TContext>, IRepositoryCrud<TEntity, TKey>
    where TContext : DbContext
    where TEntity : BaseEntity<TKey>
    where TModel : class, IDatabaseModel<TKey>
    where TKey : IEquatable<TKey>
{
    protected readonly DbSet<TModel> _dbSet;
    protected readonly IMapper _mapper;

    public RepositoryCrudBase(TContext dbContext, IMapper mapper) : base(dbContext)
    {
        _dbSet = _dbContext.Set<TModel>();
        _mapper = mapper;
    }

    public async Task<TEntity> CreateAsync(TEntity entity)
    {
        var model = MapToModel(entity);
        await _dbSet.AddAsync(model);
        await _dbContext.SaveChangesAsync();
        return MapToEntity(model);
    }
    public async Task<IEnumerable<TEntity>> GetAllAsync()
    {
        var models = await _dbSet.ToListAsync();
        return models.Select(MapToEntity);
    }

    public async Task<TEntity?> GetByIdAsync(TKey id)
    {
        var model = await _dbSet.FindAsync(id);
        if (model == null)
            return null;
        return MapToEntity(model);
    }
    public async Task UpdateAsync(TEntity entity)
    {
        var model = MapToModel(entity);
        _dbSet.Update(model);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(TEntity entity)
    {
        var model = MapToModel(entity);
        _dbSet.Remove(model);
        await _dbContext.SaveChangesAsync();
    }

    #region Mapping Methods
    protected TEntity MapToEntity(TModel model) => _mapper.Map<TEntity>(model);

    protected TModel MapToModel(TEntity entity) => _mapper.Map<TModel>(entity);
    #endregion

}