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
using System.Text.Json.Serialization;

namespace Application.Queries.Payments;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Payments)]
public class GetCheckoutSummaryQuery : IRequest<CheckoutSummaryResult>
{
    /// <summary>
    /// Required when activating a new tax profile (together with PlanType).
    /// </summary>
    public TaxReturnsPackageKey? PackageKey { get; set; }

    /// <summary>
    /// Required when activating a new tax profile (together with PackageKey).
    /// </summary>
    public PlanType? PlanType { get; set; }

    /// <summary>
    /// Required when upgrading an existing subscription. If provided, PackageKey and PlanType are ignored.
    /// </summary>
    public Guid? SubscriptionId { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class CheckoutSummaryResult
{
    /// <summary>
    /// FMTClass.ClassName + " — " + FMTClass.PlanName (e.g. "Class A — Individual Basic")
    /// </summary>
    public string PlanTitle { get; set; } = string.Empty;

    /// <summary>
    /// Per-installment base amount before any discount or VAT.
    /// </summary>
    public decimal SubtotalAmount { get; set; }

    /// <summary>
    /// VAT amount calculated on SubtotalAmount.
    /// </summary>
    public decimal VATAmount { get; set; }

    /// <summary>
    /// VAT rate applied (e.g. 7.5).
    /// </summary>
    public decimal VATRate { get; set; }

    /// <summary>
    /// Total amount before any coupon discount (SubtotalAmount + VAT).
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Human-readable plan type label.
    /// </summary>
    public string PlanType { get; set; } = string.Empty;
}

public class GetCheckoutSummaryQueryValidator : AbstractValidator<GetCheckoutSummaryQuery>
{
    public GetCheckoutSummaryQueryValidator()
    {
        // Must supply either SubscriptionId alone, or PackageKey + PlanType together — not both paths at once
        RuleFor(x => x)
            .Must(x => x.SubscriptionId.HasValue ^ (x.PackageKey.HasValue || x.PlanType.HasValue))
            .WithMessage("Provide either SubscriptionId (upgrade) or PackageKey + PlanType (new activation), not both.")
            .OverridePropertyName("Request");

        // When SubscriptionId is not provided, PackageKey + PlanType are both required together
        RuleFor(x => x.PackageKey)
            .NotNull().WithMessage("PackageKey is required when SubscriptionId is not provided")
            .IsInEnum().WithMessage("Invalid PackageKey")
            .When(x => !x.SubscriptionId.HasValue);

        RuleFor(x => x.PlanType)
            .NotNull().WithMessage("PlanType is required when SubscriptionId is not provided")
            .IsInEnum().WithMessage("Invalid PlanType")
            .When(x => !x.SubscriptionId.HasValue);

        // PackageKey and PlanType must always be supplied together — one without the other is invalid
        RuleFor(x => x.PackageKey)
            .NotNull().WithMessage("PackageKey is required when PlanType is provided")
            .When(x => x.PlanType.HasValue && !x.SubscriptionId.HasValue);

        RuleFor(x => x.PlanType)
            .NotNull().WithMessage("PlanType is required when PackageKey is provided")
            .When(x => x.PackageKey.HasValue && !x.SubscriptionId.HasValue);
    }
}

public class GetCheckoutSummaryQueryHandler : IRequestHandler<GetCheckoutSummaryQuery, CheckoutSummaryResult>
{
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IPaymentCalculationService _paymentCalculationService;
    private readonly ICurrentUserService _currentUserService;
    private readonly PaymentSettings _paymentSettings;

    public GetCheckoutSummaryQueryHandler(
        IFMTClassRepository fmtClassRepository,
        ISubscriptionRepository subscriptionRepository,
        IPaymentCalculationService paymentCalculationService,
        ICurrentUserService currentUserService,
        IOptions<PaymentSettings> paymentSettings)
    {
        _fmtClassRepository = fmtClassRepository;
        _subscriptionRepository = subscriptionRepository;
        _paymentCalculationService = paymentCalculationService;
        _currentUserService = currentUserService;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<CheckoutSummaryResult> Handle(GetCheckoutSummaryQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetCheckoutSummary: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        Domain.Entities.FMTClass fmtClass;
        PlanType planType;

        if (request.SubscriptionId.HasValue)
        {
            // Upgrade path — resolve FMTClass and PlanType from existing subscription
            var subscription = await _subscriptionRepository.GetByIdAsync(request.SubscriptionId.Value);
            if (subscription == null)
            {
                throw new DomainException(
                    userMessage: UserMessages.SubscriptionNotFound,
                    logMessage: $"GetCheckoutSummary: Subscription {request.SubscriptionId} not found",
                    errorCode: ErrorCodes.ResourceNotFound,
                    statusCode: StatusCodes.NotFound);
            }

            if (subscription.UserId != userId)
            {
                throw new DomainException(
                    userMessage: UserMessages.Forbidden,
                    logMessage: $"GetCheckoutSummary: User {userId} attempted to access Subscription {request.SubscriptionId}",
                    errorCode: ErrorCodes.UnauthorizedAccess,
                    statusCode: StatusCodes.Forbidden);
            }

            var fmtClassById = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
            if (fmtClassById == null)
            {
                throw new DomainException(
                    userMessage: UserMessages.InvalidPricingPlan,
                    logMessage: $"GetCheckoutSummary: FMTClass {subscription.FMTClassId} not found for Subscription {request.SubscriptionId}",
                    errorCode: ErrorCodes.ResourceNotFound,
                    statusCode: StatusCodes.NotFound);
            }

            fmtClass = fmtClassById;
            planType = subscription.PlanType;
        }
        else
        {
            // New activation path — resolve FMTClass from PackageKey
            var fmtClassByKey = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey!.Value);
            if (fmtClassByKey == null)
            {
                throw new DomainException(
                    userMessage: UserMessages.InvalidPricingPlan,
                    logMessage: $"GetCheckoutSummary: FMTClass not found for PackageKey {request.PackageKey}",
                    errorCode: ErrorCodes.ResourceNotFound,
                    statusCode: StatusCodes.NotFound);
            }

            fmtClass = fmtClassByKey;
            planType = request.PlanType!.Value;
        }

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, planType);
        var subtotalAmount = _paymentCalculationService.CalculatePerInstallmentAmount(totalPrice, planType);
        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(subtotalAmount, 0, _paymentSettings.VATRate);

        return new CheckoutSummaryResult
        {
            PlanTitle = $"FMT {fmtClass.ClassName} - {fmtClass.PlanName}",
            PlanType = DomainUtil.GetPlanTypeDisplayName(planType),
            SubtotalAmount = subtotalAmount,
            VATAmount = breakdown.VATAmount,
            VATRate = breakdown.VATRate,
            TotalAmount = breakdown.FinalAmount
        };
    }
}
