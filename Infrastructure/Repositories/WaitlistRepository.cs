using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository for Waitlist entity
/// REFACTORED: Now uses 2-parameter pattern (no separate WaitlistDB model)
/// </summary>
public class WaitlistRepository : RepositoryCrud<Waitlist, int>, IWaitlistRepository
{
    public WaitlistRepository(ApplicationDbContext context) : base(context)
    {
    }

    // No custom methods needed - inherits all CRUD operations from base
    // If you need custom queries, add them here
}
