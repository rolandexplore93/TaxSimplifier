using Application.Exceptions;
using Application.Interfaces;
using Domain.Aggregations;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class TaxFilingCaseRepository : RepositoryCrud<TaxFilingCase, Guid>, ITaxFilingCaseRepository
{
    private static volatile bool _refNoCounterTableEnsured;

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
        await EnsureRefNoCounterTableAsync();

        var outputParam = new SqlParameter("@nextValue", System.Data.SqlDbType.Int) { Direction = System.Data.ParameterDirection.Output };
        var taxYearParam = new SqlParameter("@taxYear", taxYear);

        await _dbContext.Database.ExecuteSqlRawAsync(@"
            MERGE INTO RefNoCounters WITH (HOLDLOCK) AS target
            USING (SELECT @taxYear AS TaxYear) AS source
            ON target.TaxYear = source.TaxYear
            WHEN MATCHED THEN
                UPDATE SET CurrentValue = target.CurrentValue + 1
            WHEN NOT MATCHED THEN
                INSERT (TaxYear, CurrentValue) VALUES (source.TaxYear, 1);
            SET @nextValue = (SELECT CurrentValue FROM RefNoCounters WHERE TaxYear = @taxYear);",
            taxYearParam, outputParam);

        return (int)outputParam.Value!;
    }

    /// <summary>
    /// Ensures the RefNoCounters table exists. Created idempotently on first use
    /// and seeded from existing TaxFilingCases data. Runs once per app lifetime.
    /// </summary>
    private async Task EnsureRefNoCounterTableAsync()
    {
        if (_refNoCounterTableEnsured) return;

        await _dbContext.Database.ExecuteSqlRawAsync(@"
            IF OBJECT_ID('RefNoCounters', 'U') IS NULL
            BEGIN
                CREATE TABLE RefNoCounters (
                    TaxYear INT NOT NULL PRIMARY KEY,
                    CurrentValue INT NOT NULL DEFAULT 0
                );
                INSERT INTO RefNoCounters (TaxYear, CurrentValue)
                SELECT TaxYear, MAX(CAST(SUBSTRING(InternalReferenceNo, LEN(InternalReferenceNo) - 5, 6) AS INT))
                FROM TaxFilingCases
                WHERE InternalReferenceNo LIKE 'FMT%NG%'
                GROUP BY TaxYear;
            END");

        _refNoCounterTableEnsured = true;
    }

    public async Task<TaxFilingCase> CreateWithUniqueRefNoAsync(TaxFilingCase taxFilingCase, int taxYear, int maxRetries = 3)
    {
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                if (attempt > 0)
                {
                    _dbContext.Entry(taxFilingCase).State = EntityState.Detached;
                    var nextNumber = await GetNextSequentialNumberForTaxYearAsync(taxYear);
                    var className = taxFilingCase.FMTClass?.ClassName;
                    if (string.IsNullOrWhiteSpace(className))
                    {
                        className = taxFilingCase.InternalReferenceNo?.Length >= 8 ? taxFilingCase.InternalReferenceNo.Substring(5, 3) : "GEN";
                    }
                    taxFilingCase.InternalReferenceNo = DomainUtil.GenerateTaxFilingInternalReferenceNo(taxYear, className, nextNumber);
                }

                await _dbSet.AddAsync(taxFilingCase);
                await _dbContext.SaveChangesAsync();
                return taxFilingCase;
            }
            catch (DbUpdateException ex) when (attempt < maxRetries && IsDuplicateKeyException(ex))
            {
                _dbContext.Entry(taxFilingCase).State = EntityState.Detached;
            }
        }

        throw new InvalidOperationException($"Failed to create tax filing case with unique reference number after {maxRetries} retries.");
    }

    private static bool IsDuplicateKeyException(DbUpdateException ex)
    {
        return ex.InnerException is SqlException sqlEx &&
               (sqlEx.Number == 2601 || sqlEx.Number == 2627);
    }

    public async Task<IEnumerable<TaxFilingCase>> GetByUserIdAsync(Guid userId)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(x => x.Subscription)
            .Include(x => x.FMTClass)
                .ThenInclude(f => f.TaxCategory)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<TaxFilingCase>> GetByAssignedToAsync(Guid assignedToUserId)
    {
        return await _dbSet
            .AsNoTracking()
            .Include(x => x.Subscription)
            .Include(x => x.FMTClass)
                .ThenInclude(f => f.TaxCategory)
            .Where(x => x.AssignedTo == assignedToUserId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Overrides the base bulk-id lookup to load <see cref="TaxFilingCase.Subscription"/>,
    /// which downstream activation/eligibility checks rely on.
    /// </summary>
    public override async Task<IEnumerable<TaxFilingCase>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids?.Distinct().ToList() ?? new List<Guid>();
        if (idList.Count == 0)
            return Array.Empty<TaxFilingCase>();

        return await _dbSet
            .AsNoTracking()
            .Include(x => x.Subscription)
            .Where(x => idList.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TaxFilingCase>> GetAllCasesAsync()
    {
        return await _dbSet
            .AsNoTracking()
            .Include(x => x.Subscription)
            .Include(x => x.FMTClass).ThenInclude(f => f.TaxCategory)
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
                (categoryGroup == TaxCategoryName.CIT_LLC && (int)x.f.TaxReturnsPackageKey >= 3000 && (int)x.f.TaxReturnsPackageKey < 4000) ||
                (categoryGroup == TaxCategoryName.CIT_PLC && (int)x.f.TaxReturnsPackageKey >= 4000 && (int)x.f.TaxReturnsPackageKey < 5000) ||
                (categoryGroup == TaxCategoryName.NGO_GTE && (int)x.f.TaxReturnsPackageKey >= 5000 && (int)x.f.TaxReturnsPackageKey < 6000) ||
                (categoryGroup == TaxCategoryName.NGO_IT && (int)x.f.TaxReturnsPackageKey >= 6000 && (int)x.f.TaxReturnsPackageKey < 7000))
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
        // - CIT_LLC: 3000-3999
        // - CIT_PLC: 4000-4999
        // - NGO_GTE: 5000-5999
        // - NGO_IT: 6000-6999
        return await _dbContext.Set<TaxFilingCase>()
            .AsNoTracking()
            .Join(_dbContext.Set<FMTClass>(), t => t.FMTClassId, f => f.Id, (t, f) => new { t, f })
            .Where(x => x.t.UserId == userId && x.t.TaxYear == taxYear)
            .Where(x =>
                (categoryGroup == TaxCategoryName.PIT_Individuals && (int)x.f.TaxReturnsPackageKey >= 1000 && (int)x.f.TaxReturnsPackageKey < 2000) ||
                (categoryGroup == TaxCategoryName.PIT_Business && (int)x.f.TaxReturnsPackageKey >= 2000 && (int)x.f.TaxReturnsPackageKey < 3000) ||
                (categoryGroup == TaxCategoryName.CIT_LLC && (int)x.f.TaxReturnsPackageKey >= 3000 && (int)x.f.TaxReturnsPackageKey < 4000) ||
                (categoryGroup == TaxCategoryName.CIT_PLC && (int)x.f.TaxReturnsPackageKey >= 4000 && (int)x.f.TaxReturnsPackageKey < 5000) ||
                (categoryGroup == TaxCategoryName.NGO_GTE && (int)x.f.TaxReturnsPackageKey >= 5000 && (int)x.f.TaxReturnsPackageKey < 6000) ||
                (categoryGroup == TaxCategoryName.NGO_IT && (int)x.f.TaxReturnsPackageKey >= 6000 && (int)x.f.TaxReturnsPackageKey < 7000))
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
                (categoryGroup == TaxCategoryName.CIT_LLC && (int)x.f.TaxReturnsPackageKey >= 3000 && (int)x.f.TaxReturnsPackageKey < 4000) ||
                (categoryGroup == TaxCategoryName.CIT_PLC && (int)x.f.TaxReturnsPackageKey >= 4000 && (int)x.f.TaxReturnsPackageKey < 5000) ||
                (categoryGroup == TaxCategoryName.NGO_GTE && (int)x.f.TaxReturnsPackageKey >= 5000 && (int)x.f.TaxReturnsPackageKey < 6000) ||
                (categoryGroup == TaxCategoryName.NGO_IT && (int)x.f.TaxReturnsPackageKey >= 6000 && (int)x.f.TaxReturnsPackageKey < 7000))
            .AnyAsync();
    }

    /// <summary>
    /// Gets paginated tax filing cases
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
                    ErrorCodes.ResourceAlreadyExists,
                    $"You already have an individual tax plan for {taxYear}. You can only have one personal tax filing per year.");
            }
        }

        // Rule 2: For PIT_Business/CIT/NGO types, BusinessName must be unique per user per year
        if ((categoryGroup == TaxCategoryName.PIT_Business ||
             categoryGroup == TaxCategoryName.CIT_LLC ||
             categoryGroup == TaxCategoryName.CIT_PLC ||
             categoryGroup == TaxCategoryName.NGO_GTE ||
             categoryGroup == TaxCategoryName.NGO_IT)
            && !string.IsNullOrWhiteSpace(businessName))
        {
            var hasSameBusinessName = await HasTaxPlanForBusinessNameAsync(userId, taxYear, businessName, categoryGroup);
            if (hasSameBusinessName)
            {
                return TaxPlanValidationResult.Fail(
                    ErrorCodes.ResourceAlreadyExists,
                    $"You already have a tax plan for '{businessName}' in {taxYear}. Each business/company can only have one tax filing per year.");
            }
        }

        return TaxPlanValidationResult.Success();
    }
}
