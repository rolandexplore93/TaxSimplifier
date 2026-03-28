using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.FMTClasses;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.FMTClass)]
public class GetFMTClassByPackageKeyQuery : IRequest<GetFMTClassByPackageKeyResult>
{
    [Required]
    public TaxReturnsPackageKey PackageKey { get; set; }
}

public class GetFMTClassByPackageKeyResult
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
}

public class GetFMTClassByPackageKeyQueryValidator : AbstractValidator<GetFMTClassByPackageKeyQuery>
{
    public GetFMTClassByPackageKeyQueryValidator()
    {
        RuleFor(x => x.PackageKey)
            .IsInEnum().WithMessage("Invalid package key");
    }
}

public class GetFMTClassByPackageKeyQueryHandler : IRequestHandler<GetFMTClassByPackageKeyQuery, GetFMTClassByPackageKeyResult>
{
    private readonly IFMTClassRepository _repository;

    public GetFMTClassByPackageKeyQueryHandler(IFMTClassRepository repository)
    {
        _repository = repository;
    }

    public async Task<GetFMTClassByPackageKeyResult> Handle(
        GetFMTClassByPackageKeyQuery request,
        CancellationToken cancellationToken)
    {
        var fmtClass = await _repository.GetByPackageKeyAsync(request.PackageKey);

        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: "FMT Class not found for the specified package key",
                logMessage: $"GetFMTClassByPackageKey: Class with key {request.PackageKey} not found",
                errorCode: ErrorCodes.FmtClassNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        return new GetFMTClassByPackageKeyResult
        {
            Id = fmtClass.Id,
            TaxCategoryId = fmtClass.TaxCategoryId,
            TaxCategoryName = fmtClass.TaxCategoryName,
            TaxCategoryDescription = fmtClass.TaxCategoryDescription,
            ClassName = fmtClass.ClassName,
            PlanName = fmtClass.PlanName,
            Description = fmtClass.Description,
            GrossIncomeFrom = fmtClass.GrossIncomeFrom,
            GrossIncomeTo = fmtClass.GrossIncomeTo,
            CostForFourInstallment = fmtClass.CostForFourInstallment,
            CostForPayOnce = fmtClass.CostForPayOnce,
            TaxReturnsPackageKey = fmtClass.TaxReturnsPackageKey,
            CreatedAt = fmtClass.CreatedAt
        };
    }
}
