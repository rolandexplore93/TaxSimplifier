using Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public abstract class RepositoryBase<TContext> : IRepositoryBase where TContext : DbContext
{
    protected readonly TContext _dbContext;

    public RepositoryBase(TContext dbContext)
    {
        _dbContext = dbContext;
    }
    public Task SaveChanges()
    {
        return _dbContext.SaveChangesAsync();
    }
}
