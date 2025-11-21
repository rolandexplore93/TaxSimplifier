using Domain.Entities;

namespace Application.Interfaces;

public interface IUserRepository : IRepositoryCrud<User, Guid>
{
}
