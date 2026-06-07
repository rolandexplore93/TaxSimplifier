using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.TaxReturns;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TaxReturns)]
public class GetAssignedTaxFilingsQuery : IRequest<GetAssignedTaxFilingsResponse>
{
    [Range(1, int.MaxValue, ErrorMessage = "Page number must be at least 1")]
    public int PageNumber { get; set; } = 1;
}

public class GetAssignedTaxFilingsResponse
{
    public AssignedTaxFilingsSummary Summary { get; set; } = new();
    public IEnumerable<AssignedTaxFilingRecord> Records { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}

public class AssignedTaxFilingsSummary
{
    public int TotalAssigned { get; set; }
    public int UrgentDeadline { get; set; }
    public int CompletedFilings { get; set; }
    public int PendingFiling { get; set; }
}

public class AssignedTaxFilingRecord
{
    public Guid TaxFilingCaseId { get; set; }
    public string Fullname { get; set; } = string.Empty;
    public string TaxFilingInternalReferenceNo { get; set; } = string.Empty;
    public string TaxCategoryName { get; set; } = string.Empty;
    public string FMTClass { get; set; } = string.Empty;
    public string BusinessName { get; set; } = "N/A";
    public int TaxYear { get; set; }
    public string SubscriptionStatus { get; set; } = string.Empty;
    public string TaxFilingStatus { get; set; } = string.Empty;
    public string ClearingForTaxFilingStatus { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateTime DueDate { get; set; }
    public bool IsOverdue { get; set; }
}

public class GetAssignedTaxFilingsQueryValidator : AbstractValidator<GetAssignedTaxFilingsQuery>
{
    public GetAssignedTaxFilingsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0");
    }
}

public class GetAssignedTaxFilingsQueryHandler : IRequestHandler<GetAssignedTaxFilingsQuery, GetAssignedTaxFilingsResponse>
{
    private const int PageSize = 50;

    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;

    public GetAssignedTaxFilingsQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IUserIdentityService userIdentityService,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _userIdentityService = userIdentityService;
        _currentUserService = currentUserService;
    }

    public async Task<GetAssignedTaxFilingsResponse> Handle(GetAssignedTaxFilingsQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var currentUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetAssignedTaxFilings: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var page = request.PageNumber < 1 ? 1 : request.PageNumber;
        var nowDate = DateTime.UtcNow.Date;

        var assignedCases = (await _taxFilingCaseRepository.GetByAssignedToAsync(currentUserId)).ToList();
        var totalAssigned = assignedCases.Count;
        var completedFilings = assignedCases.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var pendingFiling = totalAssigned - completedFilings;

        var urgentDeadline = assignedCases.Count(c =>
        {
            var urgentStart = new DateTime(c.TaxYear + 1, 3, 1);
            var urgentEnd = new DateTime(c.TaxYear + 1, 3, 30);
            return c.TaxFilingStatus != TaxFilingStatus.TaxFilingCompleted && nowDate >= urgentStart && nowDate <= urgentEnd;
        });

        var pagedCases = assignedCases
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var relatedUserIds = pagedCases
            .Select(c => c.UserId)
            .Concat(pagedCases.Where(c => c.AssignedTo.HasValue).Select(c => c.AssignedTo!.Value))
            .Distinct()
            .ToList();

        var userLookup = await _userIdentityService.GetUsersByIdsAsync(relatedUserIds);

        var records = pagedCases.Select(c =>
        {
            userLookup.TryGetValue(c.UserId, out var taxPayer);
            var fullName = taxPayer != null ? $"{taxPayer.FirstName} {taxPayer.LastName}".Trim() : "Unknown";

            string? assignee = null;
            if (c.AssignedTo.HasValue && userLookup.TryGetValue(c.AssignedTo.Value, out var assignedUser))
                assignee = $"{assignedUser.FirstName} {assignedUser.LastName}".Trim();

            var dueDate = new DateTime(c.TaxYear + 1, 3, 31);
            var isOverdue = c.TaxFilingStatus != TaxFilingStatus.TaxFilingCompleted && nowDate > dueDate;

            return new AssignedTaxFilingRecord
            {
                TaxFilingCaseId = c.Id,
                Fullname = fullName,
                TaxFilingInternalReferenceNo = c.InternalReferenceNo,
                TaxCategoryName = c.FMTClass?.TaxCategory?.CategoryName ?? "Unknown",
                FMTClass = c.FMTClass?.ClassName ?? "Unknown",
                BusinessName = c.BusinessName ?? "N/A",
                TaxYear = c.TaxYear,
                SubscriptionStatus = c.Subscription == null
                    ? "Unknown"
                    : DisplayNameHelper.GetSubscriptionStatusDisplayName(c.Subscription.SubscriptionStatus),
                TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(c.TaxFilingStatus),
                ClearingForTaxFilingStatus = DisplayNameHelper.GetClearedForTaxFilingDisplayName(c.ClearedForTaxFiling),
                Assignee = assignee,
                DueDate = dueDate,
                IsOverdue = isOverdue
            };
        }).ToList();

        return new GetAssignedTaxFilingsResponse
        {
            Summary = new AssignedTaxFilingsSummary
            {
                TotalAssigned = totalAssigned,
                UrgentDeadline = urgentDeadline,
                CompletedFilings = completedFilings,
                PendingFiling = pendingFiling
            },
            Records = records,
            TotalCount = totalAssigned,
            PageNumber = page,
            PageSize = PageSize
        };
    }
}
