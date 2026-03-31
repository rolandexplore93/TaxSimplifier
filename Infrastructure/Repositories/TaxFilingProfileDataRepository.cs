using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;

namespace Infrastructure.Repositories;

public class TaxFilingProfileDataRepository : RepositoryCrud<TaxFilingProfileData, Guid>, ITaxFilingProfileDataRepository
{
    public TaxFilingProfileDataRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }
}
