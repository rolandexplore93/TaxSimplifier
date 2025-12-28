using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class TaxCategoryRepository : RepositoryCrud<TaxCategory, Guid>, ITaxCategoryRepository
{
    public TaxCategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<bool> CategoryNameExistsAsync(string categoryName, Guid? excludeId = null)
    {
        var query = _dbSet.Where(tc => tc.CategoryName.ToLower() == categoryName.ToLower());

        if (excludeId.HasValue)
        {
            query = query.Where(tc => tc.Id != excludeId.Value);
        }

        return await query.AnyAsync();
    }

    public async Task<TaxCategory?> GetByNameAsync(string categoryName)
    {
        return await _dbSet
            .FirstOrDefaultAsync(tc => tc.CategoryName.ToLower() == categoryName.ToLower());
    }

    public async Task<bool> HasAssociatedClassesAsync(Guid categoryId)
    {
        return await _dbContext.FMTClasses
            .AnyAsync(fc => fc.TaxCategoryId == categoryId);
    }

    public async Task<(IEnumerable<TaxCategory> categories, int totalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm = null)
    {
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchLower = searchTerm.ToLower();
            var result = await base.GetPagedAsync(
                pageNumber,
                pageSize,
                tc => tc.CategoryName.ToLower().Contains(searchLower) ||
                     (tc.Description != null && tc.Description.ToLower().Contains(searchLower)));

            return (result.items.OrderBy(tc => tc.CategoryName), result.totalCount);
        }

        var baseResult = await base.GetPagedAsync(pageNumber, pageSize, null);
        return (baseResult.items.OrderBy(tc => tc.CategoryName), baseResult.totalCount);
    }
}
