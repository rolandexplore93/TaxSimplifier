using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

// NEW: 2-parameter version for entities WITHOUT separate DB models
/// <summary>
/// Repository for entities that are used directly in the database (no separate DB model)
/// Use this when Domain entity and DB schema are identical
/// </summary>
public abstract class RepositoryCrud<TEntity, TKey> : RepositoryCrudBase<ApplicationDbContext, TEntity, TKey, TEntity>
    where TEntity : BaseEntity<TKey>
    where TKey : IEquatable<TKey>
{
    public RepositoryCrud(ApplicationDbContext dbContext) : base(dbContext, null!) // No mapper needed
    {
    }
}

// EXISTING: 3-parameter version for entities WITH separate DB models (e.g., Referral system)
/// <summary>
/// Repository for entities that have a separate DB model
/// Use this when Domain entity differs from DB schema (e.g., complex mappings)
/// </summary>
public abstract class RepositoryCrud<TEntity, TKey, TModel> : RepositoryCrudBase<ApplicationDbContext, TEntity, TKey, TModel>
    where TEntity : BaseEntity<TKey>
    where TModel : class, IDatabaseModel<TKey>
    where TKey : IEquatable<TKey>
{
    public RepositoryCrud(ApplicationDbContext dbContext, IMapper mapper) : base(dbContext, mapper)
    {
    }
}

public abstract class RepositoryCrudBase<TContext, TEntity, TKey, TModel> : RepositoryBase<TContext>, IRepositoryCrud<TEntity, TKey>
    where TContext : DbContext
    where TEntity : BaseEntity<TKey>
    where TModel : class
    where TKey : IEquatable<TKey>
{
    protected readonly DbSet<TModel> _dbSet;
    protected readonly IMapper? _mapper;
    private readonly bool _isSameType;

    public RepositoryCrudBase(TContext dbContext, IMapper? mapper) : base(dbContext)
    {
        _dbSet = _dbContext.Set<TModel>();
        _mapper = mapper;
        _isSameType = typeof(TEntity) == typeof(TModel); // Check if entity and model are the same type
    }

    public async Task<TEntity> CreateAsync(TEntity entity)
    {
        var model = MapToModel(entity);
        await _dbSet.AddAsync(model);
        await _dbContext.SaveChangesAsync();
        return MapToEntity(model);
    }

    public async Task<IEnumerable<TEntity>> CreateBulkAsync(IEnumerable<TEntity> entities)
    {
        var models = entities.Select(MapToModel).ToList();
        await _dbSet.AddRangeAsync(models);
        await _dbContext.SaveChangesAsync();
        return models.Select(MapToEntity);
    }

    public async Task<IEnumerable<TEntity>> GetAllAsync(Func<TEntity, bool>? filter = null)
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

    public async Task UpdateBulkAsync(IEnumerable<TEntity> entities)
    {
        var models = entities.Select(MapToModel).ToList();
        _dbSet.UpdateRange(models);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(TEntity entity)
    {
        var model = MapToModel(entity);
        _dbSet.Remove(model);
        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteBulkAsync(IEnumerable<TEntity> entities)
    {
        var models = entities.Select(MapToModel).ToList();
        _dbSet.RemoveRange(models);
        await _dbContext.SaveChangesAsync();
    }

    #region Mapping Methods
    protected TEntity MapToEntity(TModel model)
    {
        // If Entity and Model are the same type, just cast
        if (_isSameType)
            return (TEntity)(object)model;

        // Use AutoMapper
        return _mapper!.Map<TEntity>(model);
    }

    protected TModel MapToModel(TEntity entity)
    {
        // If Entity and Model are the same type, just cast
        if (_isSameType)
            return (TModel)(object)entity;

        // Use AutoMapper
        return _mapper!.Map<TModel>(entity);
    }

    #endregion
}