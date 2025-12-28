using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.FMTClasses;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.FMTClass)]
public class GetFMTClassesByTaxCategoryQuery : IRequest<GetFMTClassesByTaxCategoryResult>
{
    public Guid TaxCategoryId { get; set; }
}

public class GetFMTClassesByTaxCategoryResult
{
    public Guid TaxCategoryId { get; set; }
    public List<FMTClassCategoryItemDto> Classes { get; set; } = new();
}

public class FMTClassCategoryItemDto
{
    public Guid Id { get; set; }
    public string ClassName { get; set; }
    public string PlanName { get; set; }
    public string? Description { get; set; }
    public decimal GrossIncomeFrom { get; set; }
    public decimal GrossIncomeTo { get; set; }
    public decimal CostForFourInstallment { get; set; }
    public decimal CostForPayOnce { get; set; }
    public TaxReturnsPackageKey TaxReturnsPackageKey { get; set; }
}

public class GetFMTClassesByTaxCategoryQueryValidator : AbstractValidator<GetFMTClassesByTaxCategoryQuery>
{
    public GetFMTClassesByTaxCategoryQueryValidator()
    {
        RuleFor(x => x.TaxCategoryId)
          .NotEmpty().WithMessage("Tax category ID is required");
    }
}

public class GetFMTClassesByTaxCategoryQueryHandler : IRequestHandler<GetFMTClassesByTaxCategoryQuery, GetFMTClassesByTaxCategoryResult>
{
    private readonly IFMTClassRepository _repository;

    public GetFMTClassesByTaxCategoryQueryHandler(IFMTClassRepository repository)
    {
        _repository = repository;
    }

    public async Task<GetFMTClassesByTaxCategoryResult> Handle(
          GetFMTClassesByTaxCategoryQuery request,
          CancellationToken cancellationToken)
    {
        var classes = await _repository.GetByTaxCategoryIdAsync(request.TaxCategoryId);

        var classDtos = classes.Select(c => new FMTClassCategoryItemDto
        {
            Id = c.Id,
            ClassName = c.ClassName,
            PlanName = c.PlanName,
            Description = c.Description,
            GrossIncomeFrom = c.GrossIncomeFrom,
            GrossIncomeTo = c.GrossIncomeTo,
            CostForFourInstallment = c.CostForFourInstallment,
            CostForPayOnce = c.CostForPayOnce,
            TaxReturnsPackageKey = c.TaxReturnsPackageKey
        }).ToList();

        return new GetFMTClassesByTaxCategoryResult
        {
            TaxCategoryId = request.TaxCategoryId,
            Classes = classDtos
        };
    }
}
