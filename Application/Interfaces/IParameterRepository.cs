using Domain.Entities;

namespace Application.Interfaces;

public interface IParameterRepository : IRepositoryCrud<Parameter, Guid>
{
    /// <summary>
    /// Returns the parameter matching the given category, optional sub-category and name.
    /// Returns null if not found.
    /// </summary>
    Task<Parameter?> GetByNameAsync(string category, string? subCategory, string name, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the decimal value for the parameter matching the given category, sub-category and name.
    /// Throws <see cref="Application.Exceptions.DomainException"/> if the row does not exist or cannot be parsed.
    /// </summary>
    Task<decimal> GetDecimalAsync(string category, string? subCategory, string name, CancellationToken cancellationToken = default);
}
