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

    //public async Task<int> GetPaidInstallmentCountAsync(Guid subscriptionId)
    //{
    //    // Counting query - no tracking needed
    //    return await _dbSet
    //        .AsNoTracking()
    //        .CountAsync(x => x.SubscriptionId == subscriptionId &&
    //                         x.PaymentStatus == PaymentStatus.Successful &&
    //                         x.InstallmentNumber.HasValue);
    //}

    /// <summary>
    /// Atomically marks a payment session as successful ONLY if it is still Initialized.
    /// Returns true if this call made the transition (first processor).
    /// Returns false if another concurrent request already processed it (idempotency).
    ///
    /// How the concurrency token makes this atomic:
    ///   EF Core includes PaymentStatus in the WHERE clause of the generated UPDATE:
    ///     UPDATE PaymentSessions SET PaymentStatus = 'Successful', PaidAt = ..., ...
    ///     WHERE Id = @id AND PaymentStatus = 'Initialized'
    ///   If two webhook requests race:
    ///     - Request A: reads Initialized, writes Successful → 1 row affected ✅
    ///     - Request B: reads Initialized, tries to write → 0 rows affected → DbUpdateConcurrencyException
    ///   Request B catches the exception and returns false, stopping duplicate processing.
    ///
    /// Unlike the previous raw SQL approach, this keeps the EF change tracker in sync so
    /// subsequent UpdateAsync calls on the same entity cannot silently revert the status.
    /// </summary>
    public async Task<bool> TryMarkAsSuccessfulAsync(Guid paymentSessionId, string? providerReference)
    {
        var session = await _dbSet.FindAsync(paymentSessionId);

        // Already processed by a previous request — nothing to do
        if (session == null || session.PaymentStatus == PaymentStatus.Successful)
            return false;

        // Only transition from Initialized; ignore Failed/Expired sessions
        if (session.PaymentStatus != PaymentStatus.Initialized)
            return false;

        session.PaymentStatus = PaymentStatus.Successful;
        session.PaidAt = DateTime.UtcNow;
        session.ProviderReference = providerReference ?? session.ProviderReference;

        try
        {
            await _dbContext.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another concurrent request updated the row first.
            // The WHERE clause matched zero rows because PaymentStatus was already changed.
            // This is expected and correct — idempotency is preserved.
            return false;
        }
    }
}
