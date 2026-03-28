using Application.DTOs.Dashboard;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Enums;
using MediatR;

namespace Application.Queries.Dashboard;

public class GetTaxExpertLeadDashboardQuery : IRequest<TaxExpertLeadDashboardResult>
{
}

public class GetTaxExpertLeadDashboardQueryHandler : IRequestHandler<GetTaxExpertLeadDashboardQuery, TaxExpertLeadDashboardResult>
{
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
            userMessage: "Please login to perform this action",
            logMessage: "GetTaxExpertLeadDashboard: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var allCases = await _taxFilingCaseRepository.GetAllCasesAsync();
        var allCasesList = allCases.ToList();
        var unassignedFilingsCount = allCasesList.Count(c => !c.AssignedTo.HasValue);

        // My assigned filings (cases assigned to TEL)
        var myAssignedCases = allCasesList.Where(c => c.AssignedTo == userId).ToList();
        var myTotalAssigned = myAssignedCases.Count;
        var myTotalCompleted = myAssignedCases.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var myTotalUncompleted = myTotalAssigned - myTotalCompleted;

        // All tax filing requests summary
        var totalFilingRequests = allCasesList.Count;
        var totalCompletedFilings = allCasesList.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var totalUncompletedFilings = totalFilingRequests - totalCompletedFilings;

        // Team performance - group by AssignedTo and calculate metrics
        var assignedCases = allCasesList.Where(c => c.AssignedTo.HasValue).ToList();
        var taxExpertIds = assignedCases.Select(c => c.AssignedTo!.Value).Distinct().ToList();

        var teamPerformance = new List<TeamMemberPerformance>();
        foreach (var expertId in taxExpertIds)
        {
            // Skip self (tax expert lead) - they're already shown in myAssignedFilingsSummary
            if (expertId == userId)
                continue;

            var expertCases = assignedCases.Where(c => c.AssignedTo == expertId).ToList();
            var expertUser = await _userIdentityService.GetUserByIdAsync(expertId);

            var expertTotalAssigned = expertCases.Count;
            var expertTotalCompleted = expertCases.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
            var expertTotalUncompleted = expertTotalAssigned - expertTotalCompleted;

            teamPerformance.Add(new TeamMemberPerformance
            {
                TaxExpertId = expertId,
                TaxExpertName = expertUser != null ? $"{expertUser.FirstName} {expertUser.LastName}" : "Unknown Expert",
                TotalAssignedFilings = expertTotalAssigned,
                TotalCompletedFilings = expertTotalCompleted,
                TotalUncompletedFilings = expertTotalUncompleted
            });
        }
        // Sort team performance by total assigned (highest first)
        teamPerformance = teamPerformance.OrderByDescending(t => t.TotalAssignedFilings).ToList();

        return new TaxExpertLeadDashboardResult
        {
            MyAssignedFilingsSummary = new FilingsSummary
            {
                TotalFilings = myTotalAssigned,
                TotalCompletedFilings = myTotalCompleted,
                TotalUncompletedFilings = myTotalUncompleted
            },
            TaxFilingRequestsSummary = new FilingsSummary
            {
                TotalFilings = totalFilingRequests,
                TotalCompletedFilings = totalCompletedFilings,
                TotalUncompletedFilings = totalUncompletedFilings
            },
            TeamPerformance = teamPerformance,
            UnAssignedFilingsCount = unassignedFilingsCount,
        };
    }
}
