using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class TestDataCleanupService : ITestDataCleanupService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationIdentityUser> _userManager;

    public TestDataCleanupService(ApplicationDbContext db, UserManager<ApplicationIdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<string?> PurgeUserByEmailAsync(string email)
    {
        var identityUser = await _userManager.FindByEmailAsync(email);
        if (identityUser == null)
            return null;

        var userId = identityUser.Id;

        // --- Resolve child IDs needed for deeper deletes ---
        var subscriptionIds = await _db.Set<Subscription>()
            .Where(s => s.UserId == userId)
            .Select(s => s.Id)
            .ToListAsync();

        var taxFilingCaseIds = await _db.Set<TaxFilingCase>()
            .Where(t => t.UserId == userId)
            .Select(t => t.Id)
            .ToListAsync();

        var bookkeepingIds = await _db.Set<Bookkeeping>()
            .Where(b => b.UserId == userId)
            .Select(b => b.Id)
            .ToListAsync();

        // --- Delete deepest children first ---

        // VATRemittances → via TaxFilingCaseId
        if (taxFilingCaseIds.Count > 0)
        {
            await _db.VATRemittances
                .Where(v => taxFilingCaseIds.Contains(v.TaxFilingCaseId))
                .ExecuteDeleteAsync();

            await _db.TaxFilingProfileData
                .Where(t => taxFilingCaseIds.Contains(t.TaxFilingCaseId))
                .ExecuteDeleteAsync();
        }

        // BookkeepingItems → via BookkeepingId
        if (bookkeepingIds.Count > 0)
        {
            await _db.BookkeepingItems
                .Where(i => bookkeepingIds.Contains(i.BookkeepingId))
                .ExecuteDeleteAsync();
        }

        // SubscriptionBillings → via SubscriptionId
        if (subscriptionIds.Count > 0)
        {
            await _db.Set<SubscriptionBilling>()
                .Where(sb => subscriptionIds.Contains(sb.SubscriptionId))
                .ExecuteDeleteAsync();
        }

        // Direct UserId-linked tables
        await _db.Set<TaxFilingCase>().Where(t => t.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<Bookkeeping>().Where(b => b.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<BankStatement>().Where(b => b.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<BankAccount>().Where(b => b.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<Subscription>().Where(s => s.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<PaymentSession>().Where(p => p.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<Transaction>().Where(t => t.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<ServiceIntent>().Where(s => s.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<FeatureEntitlement>().Where(f => f.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<ReferralWithdrawal>().Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<ReferralTracking>().Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<ReferralAccount>().Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<ReferralCode>().Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await _db.Set<Media>().Where(m => m.UploadedByUserId == userId).ExecuteDeleteAsync();
        await _db.RefreshTokens.Where(r => r.UserId == userId).ExecuteDeleteAsync();
        await _db.AuditLogs.Where(a => a.UserId == userId).ExecuteDeleteAsync();

        // Delete Identity user (also removes AspNetUserRoles, AspNetUserClaims, etc.)
        await _userManager.DeleteAsync(identityUser);

        return email;
    }
}
