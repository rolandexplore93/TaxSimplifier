using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using MediatR;

namespace Application.Queries.TaxCategories;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxCategory)]
public class GetAllTaxCategoriesQuery : IRequest<GetAllTaxCategoriesResult>
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string? SearchTerm { get; set; }
}

public class GetAllTaxCategoriesResult
{
    public List<TaxCategoryDto> Categories { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public class TaxCategoryDto
{
    public Guid Id { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int FMTClassCount { get; set; }
}

public class GetAllTaxCategoriesQueryHandler : IRequestHandler<GetAllTaxCategoriesQuery, GetAllTaxCategoriesResult>
{
    private readonly ITaxCategoryRepository _repository;
    private readonly IFMTClassRepository _fmtClassRepository;

    public GetAllTaxCategoriesQueryHandler(
        ITaxCategoryRepository repository,
        IFMTClassRepository fmtClassRepository)
    {
        _repository = repository;
        _fmtClassRepository = fmtClassRepository;
    }

    public async Task<GetAllTaxCategoriesResult> Handle(GetAllTaxCategoriesQuery request, CancellationToken cancellationToken)
    {
        var (categories, totalCount) = await _repository.GetPagedAsync(
            request.PageNumber,
            request.PageSize,
            request.SearchTerm);

        var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);

        var categoryDtos = new List<TaxCategoryDto>();
        foreach (var category in categories)
        {
            var fmtClasses = await _fmtClassRepository.GetByTaxCategoryIdAsync(category.Id);
            categoryDtos.Add(new TaxCategoryDto
            {
                Id = category.Id,
                CategoryName = category.CategoryName,
                Description = category.Description,
                CreatedAt = category.CreatedAt,
                UpdatedAt = category.UpdatedAt,
                FMTClassCount = fmtClasses.Count()
            });
        }

        return new GetAllTaxCategoriesResult
        {
            Categories = categoryDtos,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalPages = totalPages
        };
    }
}
