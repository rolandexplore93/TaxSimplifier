using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

/// <summary>
/// Repository implementation for FMTClass entity
/// </summary>
public class FMTClassRepository : RepositoryCrud<FMTClass, Guid>, IFMTClassRepository
{
    public FMTClassRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<FMTClass>> GetByTaxCategoryIdAsync(Guid taxCategoryId)
    {
        return await _dbSet
      .Where(fc => fc.TaxCategoryId == taxCategoryId)
            .OrderBy(fc => fc.GrossIncomeFrom)
         .ToListAsync();
    }

    public async Task<bool> PackageKeyExistsAsync(TaxReturnsPackageKey packageKey, Guid? excludeId = null)
    {
        var query = _dbSet.Where(fc => fc.TaxReturnsPackageKey == packageKey);

        if (excludeId.HasValue)
        {
            query = query.Where(fc => fc.Id != excludeId.Value);
        }

        return await query.AnyAsync();
    }

    public async Task<FMTClass?> GetByPackageKeyAsync(TaxReturnsPackageKey packageKey)
    {
        return await _dbSet
            .FirstOrDefaultAsync(fc => fc.TaxReturnsPackageKey == packageKey);
    }

    public async Task<(IEnumerable<FMTClass> classes, int totalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Guid? taxCategoryId = null,
        string? searchTerm = null)
    {
        if (!taxCategoryId.HasValue && string.IsNullOrWhiteSpace(searchTerm))
        {
            var baseResult = await base.GetPagedAsync(pageNumber, pageSize, null);
            return (baseResult.items.OrderBy(fc => fc.TaxCategoryName).ThenBy(fc => fc.GrossIncomeFrom), baseResult.totalCount);
        }

        if (taxCategoryId.HasValue && string.IsNullOrWhiteSpace(searchTerm))
        {
            var categoryResult = await base.GetPagedAsync(
                pageNumber,
                pageSize,
                fc => fc.TaxCategoryId == taxCategoryId.Value);
            return (categoryResult.items.OrderBy(fc => fc.GrossIncomeFrom), categoryResult.totalCount);
        }

        var query = _dbSet.AsQueryable();

        if (taxCategoryId.HasValue)
        {
            query = query.Where(fc => fc.TaxCategoryId == taxCategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchLower = searchTerm.ToLower();
            query = query.Where(fc =>
                fc.ClassName.ToLower().Contains(searchLower) ||
                fc.PlanName.ToLower().Contains(searchLower) ||
                fc.TaxCategoryName.ToLower().Contains(searchLower) ||
                (fc.Description != null && fc.Description.ToLower().Contains(searchLower)));
        }

        var totalCount = await query.CountAsync();

        var classes = await query
            .OrderBy(fc => fc.TaxCategoryName)
            .ThenBy(fc => fc.GrossIncomeFrom)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (classes, totalCount);
    }

    public async Task UpdateDenormalizedCategoryFieldsAsync(
        Guid taxCategoryId,
        string categoryName,
        string? categoryDescription)
    {
        var classes = await _dbSet
            .Where(fc => fc.TaxCategoryId == taxCategoryId)
            .ToListAsync();

        foreach (var fmtClass in classes)
        {
            fmtClass.TaxCategoryName = categoryName;
            fmtClass.TaxCategoryDescription = categoryDescription;
        }

        await _dbContext.SaveChangesAsync();
    }
}
