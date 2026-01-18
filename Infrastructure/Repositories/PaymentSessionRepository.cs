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
        // Read-only lookup by provider reference
        return await _dbSet
            .AsNoTracking()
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
}
