using Domain.Entities;

namespace Application.Interfaces;

public interface IPaymentSessionRepository : IRepositoryCrud<PaymentSession, Guid>
{
    Task<PaymentSession?> GetByPaymentReferenceAsync(string paymentReference);
    Task<PaymentSession?> GetByProviderReferenceAsync(string providerReference);
    Task<IEnumerable<PaymentSession>> GetUserPaymentSessionsAsync(Guid userId);
    Task<PaymentSession?> GetPendingByServiceIntentIdAsync(Guid serviceIntentId);
    Task<int> GetPaidInstallmentCountAsync(Guid subscriptionId);
}
