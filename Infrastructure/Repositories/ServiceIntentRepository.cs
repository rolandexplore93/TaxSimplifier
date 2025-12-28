using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ServiceIntentRepository : RepositoryCrud<ServiceIntent, Guid>, IServiceIntentRepository
{
    public ServiceIntentRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<ServiceIntent?> GetByUserIdAndServiceTypeAsync(Guid userId, Domain.Enums.ServiceType serviceType, int taxYear)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.ServiceType == serviceType)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();
    }
}
