using Application.DTOs.Dashboard;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Enums;
using MediatR;

namespace Application.Queries.Dashboard;

public class GetTaxExpertDashboardQuery : IRequest<TaxExpertDashboardResult>
{
}

public class GetTaxExpertDashboardQueryHandler : IRequestHandler<GetTaxExpertDashboardQuery, TaxExpertDashboardResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetTaxExpertDashboardQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
    }

    public async Task<TaxExpertDashboardResult> Handle(GetTaxExpertDashboardQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "GetTaxExpertDashboard: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var assignedCases = await _taxFilingCaseRepository.GetByAssignedToAsync(userId);
        var casesList = assignedCases.ToList();
        var totalAssigned = casesList.Count;
        var totalCompleted = casesList.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var totalUncompleted = totalAssigned - totalCompleted;

        return new TaxExpertDashboardResult
        {
            MyAssignedFilingsSummary = new FilingsSummary
            {
                TotalFilings = totalAssigned,
                TotalCompletedFilings = totalCompleted,
                TotalUncompletedFilings = totalUncompleted
            }
        };
    }
}
