using Application.DTOs.Payment;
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
public class GetTaxPlanCheckoutSummaryQuery : IRequest<TaxPlanCheckoutSummaryResult>
{
    /// <summary>
    /// Required for new activation path (together with PlanType).
    /// </summary>
    public TaxReturnsPackageKey? PackageKey { get; set; }

    /// <summary>
    /// For new tax plan activation (PlanType with PackageKey). For upgrade (PlanType with SubscriptionId + IsNextInstallment = false).
    /// </summary>
    public PlanType? PlanType { get; set; }

    /// <summary>
    /// Required for upgrade and next installment paths.
    /// </summary>
    public Guid? SubscriptionId { get; set; }

    /// <summary>
    /// Set to true when paying the next installment on an existing subscription.
    /// When true, only SubscriptionId is required — PlanType is read from the subscription.
    /// When false (upgrade), SubscriptionId + PlanType are both required.
    /// </summary>
    public bool IsNextInstallment { get; set; } = false;

    /// <summary>
    /// Required for new activation path — the tax year being filed for.
    /// </summary>
    public int? TaxYear { get; set; }

    /// <summary>
    /// Required for new activation when the selected package is a business or company category.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? BusinessName { get; set; }
}

public class TaxPlanCheckoutSummaryResult : CheckoutSummaryResult
{
    /// <summary>Human-readable plan type label (e.g. "Pay Once", "4 Installments").</summary>
    public string PlanType { get; set; } = string.Empty;
}

public class GetTaxPlanCheckoutSummaryQueryValidator : AbstractValidator<GetTaxPlanCheckoutSummaryQuery>
{
    public GetTaxPlanCheckoutSummaryQueryValidator()
    {
        // Path: Next installment (SubscriptionId + IsNextInstallment = true)
        // Only SubscriptionId needed; PlanType and PackageKey must not be sent
        RuleFor(x => x.SubscriptionId)
            .NotEmpty().WithMessage("SubscriptionId is required for next installment payment")
            .When(x => x.IsNextInstallment);

        RuleFor(x => x.PlanType)
            .Null().WithMessage("Only provide SubscriptionId for next installment payment.")
            .When(x => x.IsNextInstallment);

        RuleFor(x => x.PackageKey)
            .Null().WithMessage("Invalid paramter provided.")
            .When(x => x.IsNextInstallment);

        // Path: Upgrade (SubscriptionId + PlanType + IsNextInstallment = false)
        RuleFor(x => x.SubscriptionId)
            .NotEmpty().WithMessage("SubscriptionId is required for upgrade")
            .When(x => !x.IsNextInstallment && x.SubscriptionId.HasValue);

        RuleFor(x => x.PlanType)
            .NotNull().WithMessage("Plan Type is required for upgrade")
            .IsInEnum().WithMessage("Invalid Plan Type")
            .When(x => !x.IsNextInstallment && x.SubscriptionId.HasValue);

        RuleFor(x => x.PackageKey)
            .Null().WithMessage("Invalid paramter provided.")
            .When(x => !x.IsNextInstallment && x.SubscriptionId.HasValue);

        // Path: New activation (PackageKey + PlanType, no SubscriptionId)
        RuleFor(x => x.PackageKey)
            .NotNull().WithMessage("Package Key is required for new tax profile activation")
            .IsInEnum().WithMessage("Invalid PackageKey")
            .When(x => !x.IsNextInstallment && !x.SubscriptionId.HasValue);

        RuleFor(x => x.PlanType)
            .NotNull().WithMessage("Plan Type is required for new tax profile activation")
            .IsInEnum().WithMessage("Invalid Plan Type")
            .When(x => !x.IsNextInstallment && !x.SubscriptionId.HasValue);

        // Global: reject SubscriptionId + PackageKey together on any path
        RuleFor(x => x)
            .Must(x => !(x.SubscriptionId.HasValue && x.PackageKey.HasValue))
            .WithMessage("Provide with SubscriptionId or Package Key")
            .OverridePropertyName("Request");

        // New activation: TaxYear is required
        RuleFor(x => x.TaxYear)
            .NotNull().WithMessage("Tax year is required for new tax profile activation")
            .GreaterThanOrEqualTo(2026).WithMessage("Tax year must be 2026 or later")
            .LessThanOrEqualTo(DateTime.UtcNow.Year).WithMessage("Tax year cannot be in the future")
            .When(x => !x.IsNextInstallment && !x.SubscriptionId.HasValue);

        // New activation: BusinessName required for business/company packages (PackageKey >= 2000)
        RuleFor(x => x.BusinessName)
            .NotEmpty().WithMessage("Business name is required for this tax category")
            .When(x => !x.IsNextInstallment && !x.SubscriptionId.HasValue
                     && x.PackageKey.HasValue && (int)x.PackageKey.Value >= 2000);

        RuleFor(x => x.BusinessName)
            .MaximumLength(200).WithMessage("Business name cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.BusinessName));
    }
}

public class GetTaxPlanCheckoutSummaryQueryHandler : IRequestHandler<GetTaxPlanCheckoutSummaryQuery, TaxPlanCheckoutSummaryResult>
{
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IPaymentCalculationService _paymentCalculationService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly PaymentSettings _paymentSettings;

    public GetTaxPlanCheckoutSummaryQueryHandler(
        IFMTClassRepository fmtClassRepository,
        ISubscriptionRepository subscriptionRepository,
        IPaymentCalculationService paymentCalculationService,
        ICurrentUserService currentUserService,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IOptions<PaymentSettings> paymentSettings)
    {
        _fmtClassRepository = fmtClassRepository;
        _subscriptionRepository = subscriptionRepository;
        _paymentCalculationService = paymentCalculationService;
        _currentUserService = currentUserService;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<TaxPlanCheckoutSummaryResult> Handle(GetTaxPlanCheckoutSummaryQuery request, CancellationToken cancellationToken)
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
            var subscription = await _subscriptionRepository.GetByIdAsync(request.SubscriptionId.Value);
            if (subscription == null)
                throw new DomainException(
                    userMessage: UserMessages.SubscriptionNotFound,
                    logMessage: $"GetCheckoutSummary: Subscription {request.SubscriptionId} not found",
                    errorCode: ErrorCodes.ResourceNotFound,
                    statusCode: StatusCodes.NotFound);

            if (subscription.UserId != userId)
                throw new DomainException(
                    userMessage: UserMessages.Forbidden,
                    logMessage: $"GetCheckoutSummary: User {userId} attempted to access Subscription {request.SubscriptionId}",
                    errorCode: ErrorCodes.UnauthorizedAccess,
                    statusCode: StatusCodes.Forbidden);

            var fmtClassById = await _fmtClassRepository.GetByIdAsync(subscription.FMTClassId);
            if (fmtClassById == null)
                throw new DomainException(
                    userMessage: UserMessages.InvalidPricingPlan,
                    logMessage: $"GetCheckoutSummary: FMTClass {subscription.FMTClassId} not found for Subscription {request.SubscriptionId}",
                    errorCode: ErrorCodes.ResourceNotFound,
                    statusCode: StatusCodes.NotFound);

            fmtClass = fmtClassById;
            // Next installment: plan was already chosen — read it from the subscription
            planType = request.IsNextInstallment ? subscription.PlanType : request.PlanType!.Value;
        }
        else
        {
            // New activation path — validate duplicate plan rules before showing checkout
            var categoryGroup = DomainUtil.GetTaxCategoryGroup((int)request.PackageKey!);
            var validationResult = await _taxFilingCaseRepository.ValidateNewTaxPlanAsync(userId, (int)request.TaxYear!, request.BusinessName?.Trim(), categoryGroup);
            if (!validationResult.IsValid)
                throw new DomainException(validationResult.ErrorMessage!, $"Tax plan validation failed for user {userId}: {validationResult.ErrorCode}", validationResult.ErrorCode, StatusCodes.Conflict);

            // Resolve FMTClass from PackageKey
            var fmtClassByKey = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey!.Value);
            if (fmtClassByKey == null)
                throw new DomainException(UserMessages.InvalidPricingPlan, $"GetCheckoutSummary: FMTClass not found for PackageKey {request.PackageKey}", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

            fmtClass = fmtClassByKey;
            planType = request.PlanType!.Value;
        }

        var totalPrice = DomainUtil.GetTotalPrice(fmtClass, planType);
        var subtotalAmount = _paymentCalculationService.CalculatePerInstallmentAmount(totalPrice, planType);
        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(subtotalAmount, 0, _paymentSettings.VATRate);

        return new TaxPlanCheckoutSummaryResult
        {
            PlanTitle      = $"FMT {fmtClass.ClassName} - {fmtClass.PlanName}",
            PlanType       = DisplayNameHelper.GetPlanTypeDisplayName(planType),
            SubtotalAmount = subtotalAmount,
            DiscountAmount = 0,
            VATAmount      = breakdown.VATAmount,
            VATRate        = breakdown.VATRate,
            TotalAmount    = breakdown.FinalAmount
        };
    }
}
