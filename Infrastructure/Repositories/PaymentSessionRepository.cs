using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class PaymentSessionRepository : RepositoryCrud<PaymentSession, Guid>, IPaymentSessionRepository
{
    public PaymentSessionRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<PaymentSession?> GetByPaymentReferenceAsync(string paymentReference)
    {
        // No AsNoTracking - entity will be modified in webhook processing
        return await _dbSet
            .FirstOrDefaultAsync(x => x.PaymentReference == paymentReference);
    }

    public async Task<PaymentSession?> GetByProviderReferenceAsync(string providerReference)
    {
        return await _dbSet
            .FirstOrDefaultAsync(x => x.ProviderReference == providerReference);
    }

    public async Task<IEnumerable<PaymentSession>> GetUserPaymentSessionsAsync(Guid userId)
    {
        // Read-only listing for user
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<PaymentSession?> GetPendingByServiceIntentIdAsync(Guid serviceIntentId)
    {
        // Read-only lookup
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.ServiceIntentId == serviceIntentId &&
                        x.PaymentStatus == PaymentStatus.Initialized)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<int> GetPaidInstallmentCountAsync(Guid subscriptionId)
    {
        // Counting query - no tracking needed
        return await _dbSet
            .AsNoTracking()
            .CountAsync(x => x.SubscriptionId == subscriptionId &&
                             x.PaymentStatus == PaymentStatus.Successful &&
                             x.InstallmentNumber.HasValue);
    }

    /// <summary>
    /// Atomically marks a payment session as successful ONLY if it's not already successful.
    /// Returns true if this call successfully transitioned the status (i.e., first processor).
    /// Returns false if already processed by another request (idempotency).
    /// This prevents race conditions in webhook processing.
    /// 
    /// Uses raw SQL for atomic check-and-update in a single database operation.
    /// EF Core's normal read-then-update pattern has a race condition gap where
    /// multiple concurrent requests could both read "Initialized" before either updates.
    /// </summary>
    public async Task<bool> TryMarkAsSuccessfulAsync(Guid paymentSessionId, string? providerReference)
    {
        // PaymentStatus is stored as string (enum name) in database, not as integer
        var successfulStatus = PaymentStatus.Successful.ToString();
        
        // Atomic conditional update - only updates if PaymentStatus is NOT already Successful
        var rowsAffected = await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $@"UPDATE PaymentSessions 
               SET PaymentStatus = {successfulStatus}, 
                   PaidAt = {DateTime.UtcNow},
                   ProviderReference = COALESCE({providerReference}, ProviderReference)
               WHERE Id = {paymentSessionId} 
               AND PaymentStatus != {successfulStatus}");

        return rowsAffected > 0;
    }
}
