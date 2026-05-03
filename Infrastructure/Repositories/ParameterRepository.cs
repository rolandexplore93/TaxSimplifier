using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ParameterRepository : RepositoryCrud<Parameter, Guid>, IParameterRepository
{
    public ParameterRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Parameter?> GetByNameAsync(
        string category,
        string? subCategory,
        string name,
        CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Category == category &&
                p.SubCategory == subCategory &&
                p.Name == name,
                cancellationToken);
    }

    public async Task<decimal> GetDecimalAsync(
        string category,
        string? subCategory,
        string name,
        CancellationToken cancellationToken = default)
    {
        var param = await GetByNameAsync(category, subCategory, name, cancellationToken);

        if (param == null)
            throw new DomainException(
                $"System parameter '{category}/{subCategory}/{name}' is not configured",
                $"Parameter '{category}/{subCategory}/{name}' not found in database",
                ErrorCodes.ResourceNotFound,
                StatusCodes.InternalServerError);

        if (!decimal.TryParse(param.Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var value))
            throw new DomainException(
                $"System parameter '{category}/{subCategory}/{name}' has an invalid value",
                $"Parameter '{category}/{subCategory}/{name}' value '{param.Value}' cannot be parsed as decimal",
                ErrorCodes.InvalidOperation,
                StatusCodes.InternalServerError);

        return value;
    }
}

