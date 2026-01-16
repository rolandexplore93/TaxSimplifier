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
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PaymentReference == paymentReference);
    }

    public async Task<PaymentSession?> GetByProviderReferenceAsync(string providerReference)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProviderReference == providerReference);
    }

    public async Task<IEnumerable<PaymentSession>> GetUserPaymentSessionsAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<PaymentSession?> GetPendingByServiceIntentIdAsync(Guid serviceIntentId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.ServiceIntentId == serviceIntentId &&
                        x.PaymentStatus == PaymentStatus.Initialized)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<int> GetPaidInstallmentCountAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .CountAsync(x => x.SubscriptionId == subscriptionId &&
                             x.PaymentStatus == PaymentStatus.Successful &&
                             x.InstallmentNumber.HasValue);
    }
}
