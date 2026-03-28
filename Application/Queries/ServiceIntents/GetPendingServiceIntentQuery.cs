using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.ServiceIntents;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.ServiceIntents, AllowOwnerAccess = true)]
public class GetPendingServiceIntentQuery : IRequest<GetPendingServiceIntentResult?>
{
}

public class GetPendingServiceIntentResult
{
    public Guid ServiceIntentId { get; set; }
    public ServiceType ServiceType { get; set; }
    public string ServiceTypeName { get; set; }
    public int SelectedPackage { get; set; }
    public string PackageName { get; set; }
    public PlanType PlanType { get; set; }
    public string PlanTypeName { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public int? TaxYear { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class GetPendingServiceIntentQueryHandler : IRequestHandler<GetPendingServiceIntentQuery, GetPendingServiceIntentResult?>
{
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private const decimal VATRate = 7.5m;

    public GetPendingServiceIntentQueryHandler(
        IServiceIntentRepository serviceIntentRepository,
        IFMTClassRepository fmtClassRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _serviceIntentRepository = serviceIntentRepository;
        _fmtClassRepository = fmtClassRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetPendingServiceIntentResult?> Handle(GetPendingServiceIntentQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "GetPendingServiceIntent: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var pendingIntent = await _serviceIntentRepository.GetPendingByUserIdAsync(userId);

        if (pendingIntent == null)
        {
            _logger.LogInfo("No pending service intent found for user {UserId}", userId);
            return null;
        }

        string packageName = "Unknown";
        decimal subtotalAmount = 0;

        if (pendingIntent.ServiceType == ServiceType.TaxReturns)
        {
            var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)pendingIntent.SelectedPackage);
            if (fmtClass != null)
            {
                packageName = fmtClass.PlanName;
                subtotalAmount = pendingIntent.PlanType == PlanType.PayOnce
                    ? fmtClass.CostForPayOnce
                    : fmtClass.CostForFourInstallment;
            }
        }

        var vatAmount = subtotalAmount * (VATRate / 100);
        var totalAmount = subtotalAmount + vatAmount;

        _logger.LogInfo("Found pending service intent {ServiceIntentId} for user {UserId}", pendingIntent.Id, userId);

        return new GetPendingServiceIntentResult
        {
            ServiceIntentId = pendingIntent.Id,
            ServiceType = pendingIntent.ServiceType,
            ServiceTypeName = GetServiceTypeName(pendingIntent.ServiceType),
            SelectedPackage = pendingIntent.SelectedPackage,
            PackageName = packageName,
            PlanType = pendingIntent.PlanType,
            PlanTypeName = GetPlanTypeName(pendingIntent.PlanType),
            SubtotalAmount = subtotalAmount,
            VATAmount = vatAmount,
            TotalAmount = totalAmount,
            TaxYear = pendingIntent.CreatedAt.Year,
            CreatedAt = pendingIntent.CreatedAt,
            ExpiresAt = pendingIntent.ExpiresAt
        };
    }

    private string GetServiceTypeName(ServiceType serviceType)
    {
        return serviceType switch
        {
            ServiceType.TaxReturns => "Tax Returns",
            ServiceType.TIN => "TIN Registration",
            ServiceType.CAC => "CAC Registration",
            ServiceType.NIN => "NIN Verification",
            ServiceType.Consultation => "Tax Consultation",
            _ => serviceType.ToString()
        };
    }

    private string GetPlanTypeName(PlanType planType)
    {
        return planType switch
        {
            PlanType.FreeTrial => "Free Trial",
            PlanType.PayOnce => "Pay Once",
            PlanType.TwoInstallments => "2 Installments",
            PlanType.FourInstallments => "4 Installments",
            _ => planType.ToString()
        };
    }
}
