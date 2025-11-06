using Application.Common.Mappings;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Persistence.Models;

public class ApplicationIdentityUser : IdentityUser<Guid>, IMapFrom<User>
{
}
