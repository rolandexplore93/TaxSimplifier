using Application.DTOs.Dashboard;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Enums;
using MediatR;

namespace Application.Queries.Dashboard;

public class GetTPCDashboardQuery : IRequest<TPCDashboardResponse>
{
}

public class GetTPCDashboardQueryHandler : IRequestHandler<GetTPCDashboardQuery, TPCDashboardResponse>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;

    public GetTPCDashboardQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
    }

    public async Task<TPCDashboardResponse> Handle(GetTPCDashboardQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTPCDashboard: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCases = await _taxFilingCaseRepository.GetByUserIdAsync(userId);
        var casesList = taxFilingCases.ToList();

        var totalFilings = casesList.Count;
        var totalPaidFilings = casesList.Count(c => c.Subscription != null && IsPaidSubscription(c.Subscription.SubscriptionStatus));
        var totalCompleted = casesList.Count(c => c.TaxFilingStatus == TaxFilingStatus.TaxFilingCompleted);
        var totalUncompleted = totalFilings - totalCompleted;

        return new TPCDashboardResponse
        {
            MyTaxFilingsSummary = new FilingsSummary
            {
                TotalFilings = totalFilings,
                TotalPaidFilings = totalPaidFilings,
                TotalCompletedFilings = totalCompleted,
                TotalUncompletedFilings = totalUncompleted
            }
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
