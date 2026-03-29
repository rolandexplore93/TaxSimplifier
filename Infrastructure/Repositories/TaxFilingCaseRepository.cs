using Application.Exceptions;
using Application.Interfaces;
using Domain.Aggregations;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class TaxFilingCaseRepository : RepositoryCrud<TaxFilingCase, Guid>, ITaxFilingCaseRepository
{
    public TaxFilingCaseRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<TaxFilingCase?> GetBySubscriptionIdAsync(Guid subscriptionId)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubscriptionId == subscriptionId);
    }

    public async Task<TaxFilingCase?> GetByInternalReferenceNoAsync(string internalReferenceNo)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.InternalReferenceNo == internalReferenceNo);
    }

    public async Task<int> GetNextSequentialNumberForTaxYearAsync(int taxYear)
    {
        var lastCase = await _dbSet
            .AsNoTracking()
            .Where(x => x.TaxYear == taxYear)
            .OrderByDescending(x => x.InternalReferenceNo)
            .FirstOrDefaultAsync();

        if (lastCase == null)
            return 1;

        var lastNumber = lastCase.InternalReferenceNo.Split('-').Last();
        return int.TryParse(lastNumber, out var number) ? number + 1 : 1;
    }

    public async Task<IEnumerable<TaxFilingCase>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<TaxFilingCase>> GetByAssignedToAsync(Guid assignedToUserId)
    {
        return await _dbSet
            .AsNoTracking()
            .Where(x => x.AssignedTo == assignedToUserId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<TaxFilingCase>> GetAllCasesAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<bool> HasTaxPlanForBusinessNameAsync(Guid userId, int taxYear, string businessName, string categoryGroup)
    {
        return await _dbContext.Set<TaxFilingCase>()
            .AsNoTracking()
            .Join(_dbContext.Set<FMTClass>(), t => t.FMTClassId, f => f.Id, (t, f) => new { t, f })
            .Where(x => x.t.UserId == userId && x.t.TaxYear == taxYear && x.t.BusinessName == businessName)
            .Where(x =>
                (categoryGroup == TaxCategoryName.PIT_Business && (int)x.f.TaxReturnsPackageKey >= 2000 && (int)x.f.TaxReturnsPackageKey < 3000) ||
                (categoryGroup == TaxCategoryName.CIT_Company && (int)x.f.TaxReturnsPackageKey >= 3000 && (int)x.f.TaxReturnsPackageKey < 6000))
            .AnyAsync();
    }

    /// <summary>
    /// Checks if user has any tax plan in the specified category group for the given year.
    /// Used for free trial eligibility and PIT_INDIVIDUAL limit check.
    /// </summary>
    public async Task<bool> HasTaxPlanInCategoryAsync(Guid userId, int taxYear, string categoryGroup)
    {
        // Join TaxFilingCase with FMTClass to check by package key range (category group)
        // Category groups based on DomainUtil.GetTaxCategoryGroup():
        // - PIT_INDIVIDUAL: 1000-1999
        // - PIT_BUSINESS: 2000-2999
        // - CIT_COMPANY: 3000-5999
        return await _dbContext.Set<TaxFilingCase>()
            .AsNoTracking()
            .Join(_dbContext.Set<FMTClass>(), t => t.FMTClassId, f => f.Id, (t, f) => new { t, f })
            .Where(x => x.t.UserId == userId && x.t.TaxYear == taxYear)
            .Where(x =>
                (categoryGroup == TaxCategoryName.PIT_Individuals && (int)x.f.TaxReturnsPackageKey >= 1000 && (int)x.f.TaxReturnsPackageKey < 2000) ||
                (categoryGroup == TaxCategoryName.PIT_Business && (int)x.f.TaxReturnsPackageKey >= 2000 && (int)x.f.TaxReturnsPackageKey < 3000) ||
                (categoryGroup == TaxCategoryName.CIT_Company && (int)x.f.TaxReturnsPackageKey >= 3000 && (int)x.f.TaxReturnsPackageKey < 6000))
            .AnyAsync();
    }

    /// <summary>
    /// Checks if user has ever used a free trial in the specified category group (one free trial per category, ever).
    /// Uses the immutable IsFromFreeTrial flag on TaxFilingCase, which survives subscription upgrades.
    /// </summary>
    public async Task<bool> HasFreeTrialInCategoryAsync(Guid userId, string categoryGroup)
    {
        return await _dbContext.Set<TaxFilingCase>()
            .AsNoTracking()
            .Join(_dbContext.Set<FMTClass>(), t => t.FMTClassId, f => f.Id, (t, f) => new { t, f })
            .Where(x => x.t.UserId == userId && x.t.IsFromFreeTrial)
            .Where(x =>
                (categoryGroup == TaxCategoryName.PIT_Individuals && (int)x.f.TaxReturnsPackageKey >= 1000 && (int)x.f.TaxReturnsPackageKey < 2000) ||
                (categoryGroup == TaxCategoryName.PIT_Business && (int)x.f.TaxReturnsPackageKey >= 2000 && (int)x.f.TaxReturnsPackageKey < 3000) ||
                (categoryGroup == TaxCategoryName.CIT_Company && (int)x.f.TaxReturnsPackageKey >= 3000 && (int)x.f.TaxReturnsPackageKey < 6000))
            .AnyAsync();
    }

    /// <summary>
    /// Gets paginated tax filing cases with related entities for TEL/Admin view.
    /// Uses optimized single query with joins to avoid N+1 problems.
    /// Only returns cases with Active or FreeTrial subscription status.
    /// </summary>
    public async Task<(IEnumerable<TaxFilingCaseDetailView> items, int totalCount)> GetTaxFilingCasesPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = from tfc in _dbContext.Set<TaxFilingCase>().AsNoTracking()
                    join sub in _dbContext.Set<Subscription>().AsNoTracking() on tfc.SubscriptionId equals sub.Id
                    join fmt in _dbContext.Set<FMTClass>().AsNoTracking() on tfc.FMTClassId equals fmt.Id
                    join user in _dbContext.Set<ApplicationIdentityUser>().AsNoTracking() on tfc.UserId equals user.Id
                    join assignedUser in _dbContext.Set<ApplicationIdentityUser>().AsNoTracking() on tfc.AssignedTo equals assignedUser.Id into assignedJoin
                    from assigned in assignedJoin.DefaultIfEmpty()
                    where sub.SubscriptionStatus == SubscriptionStatus.Active ||
                          sub.SubscriptionStatus == SubscriptionStatus.FreeTrial
                    orderby tfc.CreatedAt descending
                    select new TaxFilingCaseDetailView
                    {
                        TaxFilingCaseId = tfc.Id,
                        InternalReferenceNo = tfc.InternalReferenceNo,
                        UserId = tfc.UserId,
                        ClientFirstName = user.FirstName ?? string.Empty,
                        ClientLastName = user.LastName ?? string.Empty,
                        TaxCategoryName = fmt.TaxCategoryName,
                        FMTClassName = fmt.ClassName,
                        TaxYear = tfc.TaxYear,
                        SubscriptionStatus = sub.SubscriptionStatus,
                        TaxFilingStatus = tfc.TaxFilingStatus,
                        ClearedForTaxFiling = tfc.ClearedForTaxFiling,
                        AssignedToUserId = tfc.AssignedTo,
                        AssignedToFirstName = assigned != null ? assigned.FirstName : null,
                        AssignedToLastName = assigned != null ? assigned.LastName : null,
                        CreatedAt = tfc.CreatedAt
                    };

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    /// <summary>
    /// Validates if user can create a new tax plan based on category rules:
    /// - PIT_INDIVIDUAL: Max 1 per user per year (personal tax - only one person)
    /// - PIT_BUSINESS/CIT_COMPANY: Multiple allowed per year, but each BusinessName must be unique
    ///   (user can have multiple businesses/companies but each with different name)
    /// </summary>
    public async Task<TaxPlanValidationResult> ValidateNewTaxPlanAsync(Guid userId, int taxYear, string? businessName, string categoryGroup)
    {
        // Rule 1: For PIT - INDIVIDUAL category, user can only have ONE per year
        if (categoryGroup == TaxCategoryName.PIT_Individuals)
        {
            var hasExistingIndividualPlan = await HasTaxPlanInCategoryAsync(userId, taxYear, categoryGroup);
            if (hasExistingIndividualPlan)
            {
                return TaxPlanValidationResult.Fail(
                    ErrorCodes.IndividualTaxPlanExists,
                    $"You already have an individual tax plan for {taxYear}. You can only have one personal tax filing per year.");
            }
        }

        // Rule 2: For PIT_Business/CIT_Company, BusinessName must be unique per user per year
        if ((categoryGroup == TaxCategoryName.PIT_Business || categoryGroup == TaxCategoryName.CIT_Company)
            && !string.IsNullOrWhiteSpace(businessName))
        {
            var hasSameBusinessName = await HasTaxPlanForBusinessNameAsync(userId, taxYear, businessName, categoryGroup);
            if (hasSameBusinessName)
            {
                return TaxPlanValidationResult.Fail(
                    ErrorCodes.DuplicateBusinessNameForYear,
                    $"You already have a tax plan for '{businessName}' in {taxYear}. Each business/company can only have one tax filing per year.");
            }
        }

        return TaxPlanValidationResult.Success();
    }
}
