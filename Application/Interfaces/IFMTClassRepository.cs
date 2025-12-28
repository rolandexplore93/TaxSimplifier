using Domain.Entities;
using Domain.Enums;

namespace Application.Interfaces;

/// <summary>
/// Repository interface for FMTClass entity operations
/// </summary>
public interface IFMTClassRepository : IRepositoryCrud<FMTClass, Guid>
{
    /// <summary>
    /// Get all FMT classes for a specific tax category
    /// </summary>
    Task<IEnumerable<FMTClass>> GetByTaxCategoryIdAsync(Guid taxCategoryId);

    /// <summary>
    /// Check if a TaxReturnsPackageKey already exists
    /// </summary>
    Task<bool> PackageKeyExistsAsync(TaxReturnsPackageKey packageKey, Guid? excludeId = null);

    /// <summary>
    /// Get FMT class by TaxReturnsPackageKey
    /// </summary>
    Task<FMTClass?> GetByPackageKeyAsync(TaxReturnsPackageKey packageKey);

    /// <summary>
    /// Get paged FMT classes with optional filtering by tax category
    /// </summary>
    Task<(IEnumerable<FMTClass> classes, int totalCount)> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Guid? taxCategoryId = null,
        string? searchTerm = null);

    /// <summary>
    /// Update denormalized tax category fields in all related classes
    /// </summary>
    Task UpdateDenormalizedCategoryFieldsAsync(Guid taxCategoryId, string categoryName, string? categoryDescription);
}
