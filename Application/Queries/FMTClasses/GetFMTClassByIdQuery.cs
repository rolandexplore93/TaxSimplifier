using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.FMTClasses;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.FMTClass)]
public class GetFMTClassByIdQuery : IRequest<GetFMTClassByIdResult>
{
    public Guid Id { get; set; }
}

public class GetFMTClassByIdResult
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
    public Guid AddedBy { get; set; }
    public Guid? LastUpdatedBy { get; set; }
}

public class GetFMTClassByIdQueryValidator : AbstractValidator<GetFMTClassByIdQuery>
{
    public GetFMTClassByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("FMT Class ID is required");
    }
}

public class GetFMTClassByIdQueryHandler : IRequestHandler<GetFMTClassByIdQuery, GetFMTClassByIdResult>
{
    private readonly IFMTClassRepository _repository;

    public GetFMTClassByIdQueryHandler(IFMTClassRepository repository)
    {
        _repository = repository;
    }

    public async Task<GetFMTClassByIdResult> Handle(GetFMTClassByIdQuery request, CancellationToken cancellationToken)
    {
        var fmtClass = await _repository.GetByIdAsync(request.Id);

        if (fmtClass == null)
        {
            throw new DomainException(
                     userMessage: "FMT Class not found",
                           logMessage: $"GetFMTClassById: Class {request.Id} not found",
                 errorCode: ErrorCodes.FmtClassNotFound,
                  statusCode: StatusCodes.NotFoundExceptionCode);
        }

        return new GetFMTClassByIdResult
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
            CreatedAt = fmtClass.CreatedAt,
            UpdatedAt = fmtClass.UpdatedAt,
            AddedBy = fmtClass.AddedBy,
            LastUpdatedBy = fmtClass.LastUpdatedBy
        };
    }
}
