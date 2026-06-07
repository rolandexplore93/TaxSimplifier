using Application.DTOs.Dashboard;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Enums;
using Domain.Helpers;
using MediatR;

namespace Application.Queries.Dashboard;

public class GetTaxExpertLeadDashboardQuery : IRequest<TaxExpertLeadDashboardResult>
{
}

public class GetTaxExpertLeadDashboardQueryHandler : IRequestHandler<GetTaxExpertLeadDashboardQuery, TaxExpertLeadDashboardResult>
{
    private const int RecentActivitiesLimit = 10;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;

    public GetTaxExpertLeadDashboardQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IUserIdentityService userIdentityService,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _userIdentityService = userIdentityService;
        _currentUserService = currentUserService;
    }

    public async Task<TaxExpertLeadDashboardResult> Handle(GetTaxExpertLeadDashboardQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTaxExpertLeadDashboard: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var allCasesRaw = (await _taxFilingCaseRepository.GetAllCasesAsync()).ToList();
        var allUsers = (await _userIdentityService.GetAllUsersAsync()).ToList();

        var userRolesLookup = allUsers.ToDictionary(u => u.UserId, u => u.Roles ?? []);

        static bool HasRole(IReadOnlyCollection<string> roles, UserRole role) =>
            roles.Any(r => string.Equals(r, role.ToString(), StringComparison.OrdinalIgnoreCase));

        // Exclude TPC-owned tax filings from TEL dashboard report.
        var allCases = allCasesRaw.Where(c => !userRolesLookup.TryGetValue(c.UserId, out var ownerRoles)  || !HasRole(ownerRoles, UserRole.TaxPractitionerClient))
                                    .ToList();

        // --- FilingsSummary ---
        var totalFilings = allCases.Count;
        var totalPaidFilings = allCases.Count(c => c.Subscription != null && IsPaidSubscription(c.Subscription.SubscriptionStatus));
        var totalCompleted = allCases.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var totalUncompleted = totalFilings - totalCompleted;

        // --- AssignmentSummary ---
        var assignedToSelf = allCases.Count(c => c.AssignedTo == userId);
        var assignedToTeam = allCases.Count(c => c.AssignedTo.HasValue && c.AssignedTo != userId);
        var totalUnassigned = allCases.Count(c => !c.AssignedTo.HasValue);

        // --- TeamPerformance ---
        var assignedCases = allCases.Where(c => c.AssignedTo.HasValue && c.AssignedTo != userId).ToList();
        var teamExpertIds = assignedCases
            .Select(c => c.AssignedTo!.Value)
            .Where(assigneeId =>
                userRolesLookup.TryGetValue(assigneeId, out var assigneeRoles)
                && (HasRole(assigneeRoles, UserRole.TaxExpertLead) || HasRole(assigneeRoles, UserRole.TaxExpert))
                && !HasRole(assigneeRoles, UserRole.TaxPractitioner))
            .Distinct()
            .ToList();

        // --- RecentActivities (last 10 by most recent UpdatedAt or CreatedAt) ---
        var recentCases = allCases
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .Take(RecentActivitiesLimit)
            .ToList();

        // Batch-fetch all user names needed for TeamPerformance and RecentActivities in one query
        var allUserIds = teamExpertIds
            .Concat(recentCases.Select(c => c.UserId))
            .Concat(recentCases.Where(c => c.AssignedTo.HasValue).Select(c => c.AssignedTo!.Value))
            .Distinct()
            .ToList();
        var userLookup = await _userIdentityService.GetUsersByIdsAsync(allUserIds);

        var teamPerformance = teamExpertIds.Select(expertId =>
        {
            var expertCases = assignedCases.Where(c => c.AssignedTo == expertId).ToList();
            userLookup.TryGetValue(expertId, out var expertUser);
            return new TeamMemberPerformance
            {
                TaxExpertId = expertId,
                TaxExpertName = expertUser != null ? $"{expertUser.FirstName} {expertUser.LastName}".Trim() : "Unknown Expert",
                TotalAssignedFilings = expertCases.Count,
                TotalCompletedFilings = expertCases.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted),
                TotalUncompletedFilings = expertCases.Count(c => c.TaxFilingStatus != TaxFilingStatus.TaxFilingCompleted)
            };
        }).OrderByDescending(t => t.TotalAssignedFilings).ToList();

        var recentActivities = recentCases.Select(c =>
        {
            userLookup.TryGetValue(c.UserId, out var taxPayer);
            var taxPayerName = taxPayer != null ? $"{taxPayer.FirstName} {taxPayer.LastName}".Trim() : "Unknown";

            var assignedExpertName = "Unassigned";
            if (c.AssignedTo.HasValue && userLookup.TryGetValue(c.AssignedTo.Value, out var assignedUser))
                assignedExpertName = $"{assignedUser.FirstName} {assignedUser.LastName}".Trim();

            return new RecentTaxFilingActivity
            {
                TaxPayerName = taxPayerName,
                TaxCategoryName = c.FMTClass?.TaxCategory?.CategoryName ?? "Unknown",
                BusinessName = string.IsNullOrWhiteSpace(c.BusinessName) ? "N/A" : c.BusinessName,
                TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(c.TaxFilingStatus),
                AssignedTo = assignedExpertName,
                LastActivity = c.UpdatedAt ?? c.CreatedAt
            };
        }).ToList();

        return new TaxExpertLeadDashboardResult
        {
            AssignmentSummary = new AssignmentSummary
            {
                AssignedToSelf = assignedToSelf,
                AssignedToTeam = assignedToTeam,
                TotalUnassigned = totalUnassigned
            },
            TaxFilingRequestsSummary = new FilingsSummary
            {
                TotalFilings = totalFilings,
                TotalPaidFilings = totalPaidFilings,
                TotalCompletedFilings = totalCompleted,
                TotalUncompletedFilings = totalUncompleted
            },
            TeamPerformance = teamPerformance,
            RecentActivities = recentActivities
        };
    }

    private static bool IsPaidSubscription(SubscriptionStatus status) => status switch
    {
        SubscriptionStatus.Active => true,
        SubscriptionStatus.Paused_PaymentDue => true,
        SubscriptionStatus.Paused_PlanUpgradeRequired => true,
        SubscriptionStatus.Terminated_NoInstallmentPaymentMade => true,
        SubscriptionStatus.Terminated_NoUpgradingPaymentMade => true,
        SubscriptionStatus.Terminated => true,
        _ => false
    };
}
