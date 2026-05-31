using Domain.Entities;

namespace Application.Interfaces;

public interface IPaymentSessionRepository : IRepositoryCrud<PaymentSession, Guid>
{
    Task<PaymentSession?> GetByPaymentReferenceAsync(string paymentReference);
    Task<PaymentSession?> GetByProviderReferenceAsync(string providerReference);
    Task<IEnumerable<PaymentSession>> GetUserPaymentSessionsAsync(Guid userId);
    Task<PaymentSession?> GetPendingByServiceIntentIdAsync(Guid serviceIntentId);
    //Task<int> GetPaidInstallmentCountAsync(Guid subscriptionId);

    /// <summary>
    /// Atomically marks a payment session as successful ONLY if it's not already successful.
    /// Returns true if this call successfully transitioned the status (first processor).
    /// Returns false if already processed (idempotency protection).
    /// </summary>
    Task<bool> TryMarkAsSuccessfulAsync(Guid paymentSessionId, string? providerReference);
}
