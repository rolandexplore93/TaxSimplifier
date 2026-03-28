using Application.DTOs.Dashboard;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Enums;
using MediatR;

namespace Application.Queries.Dashboard;

public class GetTaxPayerDashboardQuery : IRequest<TaxPayerDashboardResult>
{
}

public class GetTaxPayerDashboardQueryHandler : IRequestHandler<GetTaxPayerDashboardQuery, TaxPayerDashboardResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetTaxPayerDashboardQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
    }

    public async Task<TaxPayerDashboardResult> Handle(GetTaxPayerDashboardQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "GetTaxPayerDashboard: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var taxFilingCases = await _taxFilingCaseRepository.GetByUserIdAsync(userId);
        var casesList = taxFilingCases.ToList();
        var totalFilings = casesList.Count;
        var totalCompleted = casesList.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var totalUncompleted = totalFilings - totalCompleted;

        return new TaxPayerDashboardResult
        {
            MyTaxFilingsSummary = new FilingsSummary
            {
                TotalFilings = totalFilings,
                TotalCompletedFilings = totalCompleted,
                TotalUncompletedFilings = totalUncompleted
            }
        };
    }
}
