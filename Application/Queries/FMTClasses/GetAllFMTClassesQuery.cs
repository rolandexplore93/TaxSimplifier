using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.FMTClasses;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.FMTClass)]
public class GetAllFMTClassesQuery : IRequest<GetAllFMTClassesResult>
{
    [Range(1, int.MaxValue, ErrorMessage = "Page number must be at least 1")]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100")]
    public int PageSize { get; set; } = 50;

    public Guid? TaxCategoryId { get; set; }

    public string? SearchTerm { get; set; }
}

public class GetAllFMTClassesResult
{
    public List<FMTClassDto> Classes { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}

public class FMTClassDto
{
    public Guid Id { get; set; }
    public Guid TaxCategoryId { get; set; }
    public string TaxCategoryName { get; set; }
    public string? TaxCategoryDescription { get; set; }
    public string ClassName { get; set; }
    public string PlanName { get; set; }
    public string? Description { get; set; }
    public decimal GrossIncomeFrom { get; set; }
    public decimal GrossIncomeTo { get; set; }
    public decimal CostForFourInstallment { get; set; }
    public decimal CostForPayOnce { get; set; }
    public TaxReturnsPackageKey TaxReturnsPackageKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class GetAllFMTClassesQueryValidator : AbstractValidator<GetAllFMTClassesQuery>
{
    public GetAllFMTClassesQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0");

        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(100)
            .WithMessage("Page size cannot exceed 100");
    }
}

public class GetAllFMTClassesQueryHandler : IRequestHandler<GetAllFMTClassesQuery, GetAllFMTClassesResult>
{
    private readonly IFMTClassRepository _repository;

    public GetAllFMTClassesQueryHandler(IFMTClassRepository repository)
    {
        _repository = repository;
    }

    public async Task<GetAllFMTClassesResult> Handle(GetAllFMTClassesQuery request, CancellationToken cancellationToken)
    {
        var (classes, totalCount) = await _repository.GetPagedAsync(
            request.PageNumber,
            request.PageSize,
            request.TaxCategoryId,
            request.SearchTerm);

        var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);

        var classDtos = classes.Select(c => new FMTClassDto
        {
            Id = c.Id,
            TaxCategoryId = c.TaxCategoryId,
            TaxCategoryName = c.TaxCategoryName,
            TaxCategoryDescription = c.TaxCategoryDescription,
            ClassName = c.ClassName,
            PlanName = c.PlanName,
            Description = c.Description,
            GrossIncomeFrom = c.GrossIncomeFrom,
            GrossIncomeTo = c.GrossIncomeTo,
            CostForFourInstallment = c.CostForFourInstallment,
            CostForPayOnce = c.CostForPayOnce,
            TaxReturnsPackageKey = c.TaxReturnsPackageKey,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        }).ToList();

        return new GetAllFMTClassesResult
        {
            Classes = classDtos,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalPages = totalPages
        };
    }
}
