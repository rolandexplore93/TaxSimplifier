using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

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
    public RepositoryCrud(ApplicationDbContext dbContext) : base(dbContext, null!)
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
        _isSameType = typeof(TEntity) == typeof(TModel);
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


    public virtual async Task<bool> ExistsAsync(TKey id, CancellationToken cancellationToken = default)
    {
        if (_isSameType)
        {
            return await _dbSet.AsNoTracking()
                   .AnyAsync(e => EF.Property<TKey>(e, "Id").Equals(id), cancellationToken);
        }

        var model = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        return model != null;
    }

    public virtual async Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        if (!_isSameType)
        {
            throw new NotSupportedException("AnyAsync with Expression predicates is only supported when Entity and Model are the same type.");
        }

        var modelPredicate = ConvertExpression<TEntity, TModel>(predicate);
        return await _dbSet.AsNoTracking().AnyAsync(modelPredicate, cancellationToken);
    }

    public virtual async Task<int> CountAsync(Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        if (!_isSameType && predicate != null)
        {
            throw new NotSupportedException("CountAsync with Expression predicates is only supported when Entity and Model are the same type.");
        }

        if (predicate == null)
        {
            return await _dbSet.AsNoTracking().CountAsync(cancellationToken);
        }

        var modelPredicate = ConvertExpression<TEntity, TModel>(predicate);
        return await _dbSet.AsNoTracking().CountAsync(modelPredicate, cancellationToken);
    }

    public virtual async Task<TEntity?> FirstOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        if (!_isSameType)
        {
            throw new NotSupportedException("FirstOrDefaultAsync with Expression predicates is only supported when Entity and Model are the same type.");
        }

        var modelPredicate = ConvertExpression<TEntity, TModel>(predicate);
        var model = await _dbSet.AsNoTracking().FirstOrDefaultAsync(modelPredicate, cancellationToken);
        return model != null ? MapToEntity(model) : null;
    }

    public virtual async Task<TEntity?> SingleOrDefaultAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        if (!_isSameType)
        {
            throw new NotSupportedException("SingleOrDefaultAsync with Expression predicates is only supported when Entity and Model are the same type.");
        }

        var modelPredicate = ConvertExpression<TEntity, TModel>(predicate);
        var model = await _dbSet.AsNoTracking().SingleOrDefaultAsync(modelPredicate, cancellationToken);
        return model != null ? MapToEntity(model) : null;
    }

    public virtual async Task<IEnumerable<TEntity>> FindAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default)
    {
        if (!_isSameType)
        {
            throw new NotSupportedException("FindAsync with Expression predicates is only supported when Entity and Model are the same type.");
        }

        var modelPredicate = ConvertExpression<TEntity, TModel>(predicate);
        var models = await _dbSet.AsNoTracking().Where(modelPredicate).ToListAsync(cancellationToken);
        return models.Select(MapToEntity);
    }

    public virtual async Task<IEnumerable<TEntity>> GetByIdsAsync(IEnumerable<TKey> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        if (!idList.Any())
        {
            return Enumerable.Empty<TEntity>();
        }

        var models = await _dbSet.AsNoTracking()
            .Where(e => idList.Contains(EF.Property<TKey>(e, "Id")))
            .ToListAsync(cancellationToken);

        return models.Select(MapToEntity);
    }

    public virtual async Task DeleteByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        var model = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        if (model != null)
        {
            _dbSet.Remove(model);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public virtual async Task DeleteByIdsAsync(IEnumerable<TKey> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.ToList();
        if (!idList.Any())
        {
            return;
        }

        var models = await _dbSet
                   .Where(e => idList.Contains(EF.Property<TKey>(e, "Id")))
               .ToListAsync(cancellationToken);

        if (models.Any())
        {
            _dbSet.RemoveRange(models);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public virtual async Task<(IEnumerable<TEntity> items, int totalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<TEntity, bool>>? filter = null,
        CancellationToken cancellationToken = default)
    {
        if (!_isSameType && filter != null)
        {
            throw new NotSupportedException("GetPagedAsync with Expression filters is only supported when Entity and Model are the same type.");
        }

        IQueryable<TModel> query = _dbSet.AsNoTracking();

        if (filter != null)
        {
            var modelFilter = ConvertExpression<TEntity, TModel>(filter);
            query = query.Where(modelFilter);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var models = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var entities = models.Select(MapToEntity);

        return (entities, totalCount);
    }


    #region Mapping Methods

    protected TEntity MapToEntity(TModel model)
    {
        if (_isSameType)
            return (TEntity)(object)model;

        return _mapper!.Map<TEntity>(model);
    }

    protected TModel MapToModel(TEntity entity)
    {
        if (_isSameType)
            return (TModel)(object)entity;

        return _mapper!.Map<TModel>(entity);
    }

    private Expression<Func<TTarget, bool>> ConvertExpression<TSource, TTarget>(Expression<Func<TSource, bool>> sourceExpression)
    {
        var parameter = Expression.Parameter(typeof(TTarget), sourceExpression.Parameters[0].Name);
        var body = new ExpressionConverter<TSource, TTarget>(parameter).Visit(sourceExpression.Body);
        return Expression.Lambda<Func<TTarget, bool>>(body!, parameter);
    }

    private class ExpressionConverter<TSource, TTarget> : ExpressionVisitor
    {
        private readonly ParameterExpression _parameter;

        public ExpressionConverter(ParameterExpression parameter)
        {
            _parameter = parameter;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            return _parameter;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Member.DeclaringType == typeof(TSource))
            {
                var targetMember = typeof(TTarget).GetProperty(node.Member.Name);
                if (targetMember != null)
                {
                    return Expression.Property(Visit(node.Expression)!, targetMember);
                }
            }
            return base.VisitMember(node);
        }
    }

    #endregion
}