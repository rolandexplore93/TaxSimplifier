using Domain.Entities;

namespace Application.Interfaces;

public interface ITransactionRepository : IRepositoryCrud<Transaction, Guid>
{
    Task<IEnumerable<Transaction>> GetByPaymentSessionIdAsync(Guid paymentSessionId);
    Task<Transaction?> GetByProviderReferenceAsync(string providerReference);
    Task<IEnumerable<Transaction>> GetByUserIdAsync(Guid userId);
}
