using Domain.Entities;

namespace Application.Interfaces;

public interface IBankAccountRepository : IRepositoryCrud<BankAccount, Guid>
{
    Task<IEnumerable<BankAccount>> GetByUserIdAsync(Guid userId);
    Task<BankAccount?> FindExistingAccountAsync(Guid userId, string accountNumber, string bankName);
}
