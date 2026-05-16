using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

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
    public decimal VATRate { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public int? TaxYear { get; set; }
    public string? BusinessName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class GetPendingServiceIntentQueryHandler : IRequestHandler<GetPendingServiceIntentQuery, GetPendingServiceIntentResult?>
{
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly PaymentSettings _paymentSettings;

    public GetPendingServiceIntentQueryHandler(
        IServiceIntentRepository serviceIntentRepository,
        IFMTClassRepository fmtClassRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IOptions<PaymentSettings> paymentSettings)
    {
        _serviceIntentRepository = serviceIntentRepository;
        _fmtClassRepository = fmtClassRepository;
        _currentUserService = currentUserService;
        _logger = logger;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<GetPendingServiceIntentResult?> Handle(GetPendingServiceIntentQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetPendingServiceIntent: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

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
                subtotalAmount = DomainUtil.GetTotalPrice(fmtClass, pendingIntent.PlanType);
            }
        }

        var vatRate = _paymentSettings.VATRate;
        var vatAmount = subtotalAmount * (vatRate / 100);
        var totalAmount = subtotalAmount + vatAmount;

        _logger.LogInfo("Found pending service intent {ServiceIntentId} for user {UserId}", pendingIntent.Id, userId);

        return new GetPendingServiceIntentResult
        {
            ServiceIntentId = pendingIntent.Id,
            ServiceType = pendingIntent.ServiceType,
            ServiceTypeName = DisplayNameHelper.GetServiceTypeDisplayName(pendingIntent.ServiceType),
            SelectedPackage = pendingIntent.SelectedPackage,
            PackageName = packageName,
            PlanType = pendingIntent.PlanType,
            PlanTypeName = DisplayNameHelper.GetPlanTypeDisplayName(pendingIntent.PlanType),
            SubtotalAmount = subtotalAmount,
            VATRate = vatRate,
            VATAmount = vatAmount,
            TotalAmount = totalAmount,
            TaxYear = pendingIntent.CreatedAt.Year,
            BusinessName = pendingIntent.BusinessName,
            CreatedAt = pendingIntent.CreatedAt,
            ExpiresAt = pendingIntent.ExpiresAt
        };
    }
}
