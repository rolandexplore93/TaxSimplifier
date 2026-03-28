using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using MediatR;

namespace Application.Queries.TaxCategories;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxCategory)]
public class GetTaxCategoryByIdQuery : IRequest<GetTaxCategoryByIdResult>
{
    public Guid Id { get; set; }
}

public class GetTaxCategoryByIdResult
{
    public Guid Id { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int FMTClassCount { get; set; }
    public List<FMTClassSummaryDto> FMTClasses { get; set; } = new();
}

public class FMTClassSummaryDto
{
    public Guid Id { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public decimal GrossIncomeFrom { get; set; }
    public decimal GrossIncomeTo { get; set; }
    public decimal CostForPayOnce { get; set; }
}

public class GetTaxCategoryByIdQueryHandler : IRequestHandler<GetTaxCategoryByIdQuery, GetTaxCategoryByIdResult>
{
    private readonly ITaxCategoryRepository _repository;
    private readonly IFMTClassRepository _fmtClassRepository;

    public GetTaxCategoryByIdQueryHandler(
        ITaxCategoryRepository repository,
        IFMTClassRepository fmtClassRepository)
    {
        _repository = repository;
        _fmtClassRepository = fmtClassRepository;
    }

    public async Task<GetTaxCategoryByIdResult> Handle(GetTaxCategoryByIdQuery request, CancellationToken cancellationToken)
    {
        var taxCategory = await _repository.GetByIdAsync(request.Id);

        if (taxCategory == null)
        {
            throw new DomainException(
                userMessage: "Tax category not found",
                logMessage: $"GetTaxCategoryById: Category {request.Id} not found",
                errorCode: ErrorCodes.TaxCategoryNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var fmtClasses = await _fmtClassRepository.GetByTaxCategoryIdAsync(request.Id);
        var fmtClassDtos = fmtClasses.Select(fc => new FMTClassSummaryDto
        {
            Id = fc.Id,
            ClassName = fc.ClassName,
            PlanName = fc.PlanName,
            GrossIncomeFrom = fc.GrossIncomeFrom,
            GrossIncomeTo = fc.GrossIncomeTo,
            CostForPayOnce = fc.CostForPayOnce
        }).ToList();

        return new GetTaxCategoryByIdResult
        {
            Id = taxCategory.Id,
            CategoryName = taxCategory.CategoryName,
            Description = taxCategory.Description,
            CreatedAt = taxCategory.CreatedAt,
            UpdatedAt = taxCategory.UpdatedAt,
            FMTClassCount = fmtClassDtos.Count,
            FMTClasses = fmtClassDtos
        };
    }
}
