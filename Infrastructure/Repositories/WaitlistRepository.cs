using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;

namespace Infrastructure.Repositories;

public class WaitlistRepository : RepositoryCrud<Waitlist, int, WaitlistDB>, IWaitlistRepository
{
    public WaitlistRepository(ApplicationDbContext dbContext, IMapper mapper) : base(dbContext, mapper)
    {
    }

}
