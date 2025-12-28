using Domain.Entities;

namespace Application.Interfaces;

/// <summary>
/// Repository interface for TaxCategory entity operations
/// </summary>
public interface ITaxCategoryRepository : IRepositoryCrud<TaxCategory, Guid>
{
    /// <summary>
    /// Check if a category name already exists (case-insensitive)
    /// </summary>
    Task<bool> CategoryNameExistsAsync(string categoryName, Guid? excludeId = null);
    
    /// <summary>
    /// Get tax category by name
    /// </summary>
    Task<TaxCategory?> GetByNameAsync(string categoryName);
    
    /// <summary>
    /// Check if category has associated FMT classes
    /// </summary>
    Task<bool> HasAssociatedClassesAsync(Guid categoryId);
    
    /// <summary>
    /// Get categories with pagination and search
    /// </summary>
    Task<(IEnumerable<TaxCategory> categories, int totalCount)> GetPagedAsync(
        int pageNumber, 
        int pageSize, 
        string? searchTerm = null);
}
