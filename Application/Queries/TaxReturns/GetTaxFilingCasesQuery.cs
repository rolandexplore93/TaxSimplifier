using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetTaxFilingCasesQuery : IRequest<GetTaxFilingCasesResult>
{
    [Range(1, int.MaxValue, ErrorMessage = "Page number must be at least 1")]
    public int PageNumber { get; set; } = 1;
    [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100")]
    public int PageSize { get; set; } = 50;
}

public class GetTaxFilingCasesResult
{
    public IEnumerable<TaxFilingCaseItem> Items { get; set; } = new List<TaxFilingCaseItem>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

public class TaxFilingCaseItem
{
    public string InternalReferenceNo { get; set; } = string.Empty;
    public string ClientName { get; set; } = string.Empty;
    public string TaxCategoryName { get; set; } = string.Empty;
    public string FMTClass { get; set; } = string.Empty;
    public int TaxYear { get; set; }
    public string SubscriptionStatus { get; set; } = string.Empty;
    public string TaxFilingStatus { get; set; } = string.Empty;
    public string ClearedForTaxFilingStatus { get; set; } = string.Empty;
    public AssignedExpertInfo? AssignedTo { get; set; }
}

public class AssignedExpertInfo
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class GetTaxFilingCasesQueryValidator : AbstractValidator<GetTaxFilingCasesQuery>
{
    public GetTaxFilingCasesQueryValidator()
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

public class GetTaxFilingCasesQueryHandler : IRequestHandler<GetTaxFilingCasesQuery, GetTaxFilingCasesResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;

    public GetTaxFilingCasesQueryHandler(ITaxFilingCaseRepository taxFilingCaseRepository)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
    }

    public async Task<GetTaxFilingCasesResult> Handle(
        GetTaxFilingCasesQuery request,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _taxFilingCaseRepository.GetTaxFilingCasesPagedAsync(
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var mappedItems = items.Select(item => new TaxFilingCaseItem
        {
            InternalReferenceNo = item.InternalReferenceNo,
            ClientName = $"{item.ClientFirstName} {item.ClientLastName}".Trim(),
            TaxCategoryName = item.TaxCategoryName,
            FMTClass = item.FMTClassName,
            TaxYear = item.TaxYear,
            SubscriptionStatus = DisplayNameHelper.GetSubscriptionStatusDisplayName(item.SubscriptionStatus),
            TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(item.TaxFilingStatus),
            ClearedForTaxFilingStatus = DisplayNameHelper.GetClearedForTaxFilingDisplayName(item.ClearedForTaxFiling),
            AssignedTo = item.AssignedToUserId.HasValue
                ? new AssignedExpertInfo
                {
                    UserId = item.AssignedToUserId.Value,
                    Name = $"{item.AssignedToFirstName} {item.AssignedToLastName}".Trim()
                }
                : null
        }).ToList();

        return new GetTaxFilingCasesResult
        {
            Items = mappedItems,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        };
    }
}
