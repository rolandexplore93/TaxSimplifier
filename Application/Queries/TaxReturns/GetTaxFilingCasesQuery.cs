using Application.Interfaces;
using Application.Exceptions;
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
public class GetTaxFilingCasesQuery : IRequest<GetTaxFilingCasesResponse>
{
    [Range(1, int.MaxValue, ErrorMessage = "Page number must be at least 1")]
    public int PageNumber { get; set; } = 1;
}

public class GetTaxFilingCasesResponse
{
    public TaxFilingCasesSummary Summary { get; set; } = new();
    public IEnumerable<TaxFilingCaseRecord> Records { get; set; } = new List<TaxFilingCaseRecord>();
    public IEnumerable<TaxExpertListItem> TaxExpertList { get; set; } = new List<TaxExpertListItem>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
}

public class TaxFilingCasesSummary
{
    public int TotalFreeTrial { get; set; }
    public int TotalPaid { get; set; }
    public int UrgentDeadline { get; set; }
    public int TotalClearedForFiling { get; set; }
    public int TotalFilingRequest { get; set; }
}

public class TaxFilingCaseRecord
{
    public Guid TaxFilingCaseId { get; set; }
    public string Fullname { get; set; } = string.Empty;
    public string BusinessName { get; set; } = "N/A";
    public string TaxFilingInternalReferenceNo { get; set; } = string.Empty;
    public string TaxCategoryName { get; set; } = string.Empty;
    public string FMTClass { get; set; } = string.Empty;
    public int TaxYear { get; set; }
    public string SubscriptionStatus { get; set; } = string.Empty;
    public string TaxFilingStatus { get; set; } = string.Empty;
    public string ClearedForTaxFilingStatus { get; set; } = string.Empty;
    public string? Assignee { get; set; }
    public DateTime DueDate { get; set; }
    public bool IsOverdue { get; set; }
}

public class TaxExpertListItem
{
    public Guid Id { get; set; }
    public string Fullname { get; set; } = string.Empty;
}

public class GetTaxFilingCasesQueryValidator : AbstractValidator<GetTaxFilingCasesQuery>
{
    public GetTaxFilingCasesQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0");
    }
}

public class GetTaxFilingCasesQueryHandler : IRequestHandler<GetTaxFilingCasesQuery, GetTaxFilingCasesResponse>
{
    private const int PageSize = 50;

    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;

    public GetTaxFilingCasesQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IUserIdentityService userIdentityService,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _userIdentityService = userIdentityService;
        _currentUserService = currentUserService;
    }

    public async Task<GetTaxFilingCasesResponse> Handle(GetTaxFilingCasesQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        _ = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTaxFilingCases: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var requesterRoles = userContext.Roles ?? [];
        var requesterIsFullAccess = requesterRoles.Any(r =>
            string.Equals(r, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, UserRole.Support.ToString(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(r, UserRole.Developer.ToString(), StringComparison.OrdinalIgnoreCase));
        var requesterIsTel = requesterRoles.Any(r => string.Equals(r, UserRole.TaxExpertLead.ToString(), StringComparison.OrdinalIgnoreCase));

        var page = request.PageNumber < 1 ? 1 : request.PageNumber;
        var nowDate = DateTime.UtcNow.Date;

        var allCases = (await _taxFilingCaseRepository.GetAllCasesAsync()).ToList();

        var allUserIds = allCases
            .Select(c => c.UserId)
            .Concat(allCases.Where(c => c.AssignedTo.HasValue).Select(c => c.AssignedTo!.Value))
            .Distinct()
            .ToList();

        var userLookup = await _userIdentityService.GetUsersByIdsAsync(allUserIds);

        var allUsers = (await _userIdentityService.GetAllUsersAsync()).ToList();
        var allCaseOwnerIds = allCases.Select(c => c.UserId).Distinct().ToHashSet();
        var userRolesLookup = allUsers
            .Where(u => allCaseOwnerIds.Contains(u.UserId))
            .ToDictionary(u => u.UserId, u => u.Roles ?? []);

        bool IsTpcCase(Domain.Entities.TaxFilingCase c)
        {
            return userRolesLookup.TryGetValue(c.UserId, out var roles)
                && roles.Any(r => string.Equals(r, UserRole.TaxPractitionerClient.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        bool IsTpnCase(Domain.Entities.TaxFilingCase c)
        {
            return userRolesLookup.TryGetValue(c.UserId, out var roles)
                && roles.Any(r => string.Equals(r, UserRole.TaxPractitioner.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        bool IsAssignedToTpnOrTpc(Domain.Entities.TaxFilingCase c)
        {
            if (!c.AssignedTo.HasValue)
                return false;

            return userRolesLookup.TryGetValue(c.AssignedTo.Value, out var roles)
                && roles.Any(r =>
                    string.Equals(r, UserRole.TaxPractitioner.ToString(), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(r, UserRole.TaxPractitionerClient.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        var visibleCases = requesterIsFullAccess
            ? allCases
            : requesterIsTel
                ? allCases.Where(c => !IsTpcCase(c) && !IsTpnCase(c) && !IsAssignedToTpnOrTpc(c)).ToList()
                : allCases;

        var nonTpcCases = visibleCases.Where(c => !IsTpcCase(c)).ToList();

        var totalFreeTrial = visibleCases.Count(c => c.Subscription?.SubscriptionStatus == SubscriptionStatus.FreeTrial);
        var totalPaid = visibleCases.Count(c => c.Subscription != null && c.Subscription.SubscriptionStatus != SubscriptionStatus.FreeTrial);
        var urgentDeadline = visibleCases.Count(c =>
        {
            var urgentStart = new DateTime(c.TaxYear + 1, 3, 1);
            var urgentEnd = new DateTime(c.TaxYear + 1, 3, 30);
            return c.TaxFilingStatus != TaxFilingStatus.TaxFilingCompleted && nowDate >= urgentStart && nowDate <= urgentEnd;
        });
        var totalClearedForFiling = nonTpcCases.Count(c => c.ClearedForTaxFiling == ClearedForTaxFiling.Cleared);
        var totalFilingRequest = nonTpcCases.Count;

        var pagedCases = visibleCases
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var records = pagedCases.Select(c =>
        {
            userLookup.TryGetValue(c.UserId, out var owner);
            var fullname = owner != null ? $"{owner.FirstName} {owner.LastName}".Trim() : "Unknown";

            string? assignee = null;
            if (c.AssignedTo.HasValue && userLookup.TryGetValue(c.AssignedTo.Value, out var assignedUser))
                assignee = $"{assignedUser.FirstName} {assignedUser.LastName}".Trim();

            var dueDate = new DateTime(c.TaxYear + 1, 3, 31);
            var isOverdue = c.TaxFilingStatus != TaxFilingStatus.TaxFilingCompleted && nowDate > dueDate;

            return new TaxFilingCaseRecord
            {
                TaxFilingCaseId = c.Id,
                Fullname = fullname,
                BusinessName = string.IsNullOrWhiteSpace(c.BusinessName) ? "N/A" : c.BusinessName,
                TaxFilingInternalReferenceNo = c.InternalReferenceNo,
                TaxCategoryName = c.FMTClass?.TaxCategory?.CategoryName ?? "Unknown",
                FMTClass = c.FMTClass?.ClassName ?? "Unknown",
                TaxYear = c.TaxYear,
                SubscriptionStatus = c.Subscription == null
                    ? "Unknown"
                    : DisplayNameHelper.GetSubscriptionStatusDisplayName(c.Subscription.SubscriptionStatus),
                TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(c.TaxFilingStatus),
                ClearedForTaxFilingStatus = DisplayNameHelper.GetClearedForTaxFilingDisplayName(c.ClearedForTaxFiling),
                Assignee = assignee,
                DueDate = dueDate,
                IsOverdue = isOverdue
            };
        }).ToList();

        var taxExpertList = (await _userIdentityService.GetAllUsersAsync())
            .Where(u => u.Roles.Any(r => string.Equals(r, UserRole.TaxExpertLead.ToString(), StringComparison.OrdinalIgnoreCase)
                                      || string.Equals(r, UserRole.TaxExpert.ToString(), StringComparison.OrdinalIgnoreCase)))
            .Where(u => !u.Roles.Any(r => string.Equals(r, UserRole.TaxPractitioner.ToString(), StringComparison.OrdinalIgnoreCase)))
            .Select(u => new TaxExpertListItem
            {
                Id = u.UserId,
                Fullname = $"{u.FirstName} {u.LastName}".Trim()
            })
            .DistinctBy(x => x.Id)
            .ToList();

        return new GetTaxFilingCasesResponse
        {
            Summary = new TaxFilingCasesSummary
            {
                TotalFreeTrial = totalFreeTrial,
                TotalPaid = totalPaid,
                UrgentDeadline = urgentDeadline,
                TotalClearedForFiling = totalClearedForFiling,
                TotalFilingRequest = totalFilingRequest
            },
            Records = records,
            TaxExpertList = taxExpertList,
            TotalCount = visibleCases.Count,
            PageNumber = page,
            PageSize = PageSize
        };
    }
}
