using Application.DTOs.Dashboard;
using Application.Exceptions;
using Application.Interfaces;
using Application.Queries.Users;
using Authorization.Behaviors;
using Domain.Enums;
using Domain.Helpers;
using MediatR;

namespace Application.Queries.Dashboard;

public class GetTPNDashboardQuery : IRequest<TPNDashboardResponse>
{
}

public class GetTPNDashboardQueryHandler : IRequestHandler<GetTPNDashboardQuery, TPNDashboardResponse>
{
    private const int RecentActivitiesLimit = 10;
    private const int IdentityPageSize = 200;

    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;

    public GetTPNDashboardQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IUserIdentityService userIdentityService,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _userIdentityService = userIdentityService;
        _currentUserService = currentUserService;
    }

    public async Task<TPNDashboardResponse> Handle(GetTPNDashboardQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var tpnUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTPNDashboard: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var allClients = new List<TpnClientItem>();
        var page = 1;

        while (true)
        {
            var (clientsPage, totalCount) = await _userIdentityService.GetTpcClientsByTpnAsync(tpnUserId, page, IdentityPageSize);
            if (clientsPage.Count == 0)
                break;

            allClients.AddRange(clientsPage);

            if (allClients.Count >= totalCount)
                break;

            page++;
        }

        var clientIds = allClients.Select(c => c.UserId).ToHashSet();
        var allCases = (await _taxFilingCaseRepository.GetAllCasesAsync())
            .Where(c => clientIds.Contains(c.UserId))
            .ToList();

        var totalPendingTaxProfiles = allCases.Count(c => c.Subscription != null && c.Subscription.SubscriptionStatus == SubscriptionStatus.InActive);
        var totalActivatedTaxProfiles = allCases.Count - totalPendingTaxProfiles;
        var totalCompleted = allCases.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var totalUncompleted = allCases.Count - totalCompleted;

        var clientLookup = allClients.ToDictionary(c => c.UserId, c => c.TaxPayer);

        var recentActivities = allCases
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .Take(RecentActivitiesLimit)
            .Select(c => new TPNRecentTaxFilingActivity
            {
                TaxInternalReferenceNo = c.InternalReferenceNo,
                TaxPayerName = clientLookup.TryGetValue(c.UserId, out var taxPayerName) ? taxPayerName : "Unknown",
                TaxCategoryName = c.FMTClass?.TaxCategory?.CategoryName ?? "Unknown",
                BusinessName = string.IsNullOrWhiteSpace(c.BusinessName) ? "N/A" : c.BusinessName,
                TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(c.TaxFilingStatus),
                LastActivity = c.UpdatedAt ?? c.CreatedAt
            })
            .ToList();

        return new TPNDashboardResponse
        {
            TaxFilingRequestsSummary = new TPNFilingsSummary
            {
                TotalClients = allClients.Count,
                TotalActivatedTaxProfiles = totalActivatedTaxProfiles,
                TotalPendingTaxProfiles = totalPendingTaxProfiles,
                TotalCompletedFilings = totalCompleted,
                TotalUncompletedFilings = totalUncompleted
            },
            RecentActivities = recentActivities
        };
    }
}
