using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Payments;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Payments)]
public class ManualFulfillPaymentCommand : IRequest<ManualFulfillPaymentResult>
{
    [Required]
    public string PaymentReference { get; set; } = string.Empty;
    [Required]
    public Guid UserId { get; set; }
    public string? TIN { get; set; }
    [Required]
    [MaxLength(500)]
    public string AdminNotes { get; set; } = string.Empty;
    [JsonIgnore]
    public Guid AdminUserId { get; set; }
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class ManualFulfillPaymentResult
{
    public Guid PaymentSessionId { get; set; }
    public string PaymentReference { get; set; } = string.Empty;
    public Guid? SubscriptionId { get; set; }
    public string FulfillmentStatus { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class ManualFulfillPaymentCommandValidator : AbstractValidator<ManualFulfillPaymentCommand>
{
    public ManualFulfillPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentReference)
            .NotEmpty()
            .WithMessage("Payment reference is required");

        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.AdminNotes)
            .NotEmpty()
            .WithMessage("Admin notes are required for manual fulfillment")
            .MaximumLength(500)
            .WithMessage("Admin notes cannot exceed 500 characters");
    }
}

public class ManualFulfillPaymentCommandHandler : IRequestHandler<ManualFulfillPaymentCommand, ManualFulfillPaymentResult>
{
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IPaymentFulfillmentService _fulfillmentService;
    private readonly ICouponCodeRepository _couponCodeRepository;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ITransactionRepository _transactionRepository;

    public ManualFulfillPaymentCommandHandler(
        IPaymentSessionRepository paymentSessionRepository,
        ISubscriptionRepository subscriptionRepository,
        IFMTClassRepository fmtClassRepository,
        IPaymentFulfillmentService fulfillmentService,
        ICouponCodeRepository couponCodeRepository,
        IAuditService auditService,
        ILoggerManager logger,
        ITransactionRepository transactionRepository)
    {
        _paymentSessionRepository = paymentSessionRepository;
        _subscriptionRepository = subscriptionRepository;
        _fmtClassRepository = fmtClassRepository;
        _fulfillmentService = fulfillmentService;
        _couponCodeRepository = couponCodeRepository;
        _auditService = auditService;
        _logger = logger;
        _transactionRepository = transactionRepository;
    }

    public async Task<ManualFulfillPaymentResult> Handle(ManualFulfillPaymentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInfo("Manual fulfillment requested for PaymentReference: {PaymentReference}, UserId: {UserId}", request.PaymentReference, request.UserId);
        var paymentSession = await _paymentSessionRepository.GetByPaymentReferenceAsync(request.PaymentReference);
        if (paymentSession == null)
        {
            throw new DomainException(
                userMessage: "Payment session not found",
                logMessage: $"PaymentSession not found for reference: {request.PaymentReference}",
                errorCode: "PAYMENT_SESSION_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }
        if (paymentSession.UserId != request.UserId)
        {
            throw new DomainException(
                userMessage: "User ID does not match the payment session owner",
                logMessage: $"UserId mismatch. Provided: {request.UserId}, PaymentSession: {paymentSession.UserId}",
                errorCode: "USER_ID_MISMATCH",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }
        if (paymentSession.PaymentStatus != PaymentStatus.Successful)
        {
            throw new DomainException(
                userMessage: $"This payment was not completed by the user. Request receipt from this user and check with ops team to verify with our payment provider.",
                logMessage: $"Invalid PaymentStatus: {paymentSession.PaymentStatus} for PaymentReference: {request.PaymentReference}",
                errorCode: "INVALID_PAYMENT_STATUS",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        Guid? subscriptionId = paymentSession.SubscriptionId;
        string fulfillmentStatus;
        string message;

        if (subscriptionId.HasValue)
        {
            // Subscription already exists - check if billing needs to be updated
            var existingSubscription = await _subscriptionRepository.GetByIdAsync(subscriptionId.Value);

            if (existingSubscription == null)
            {
                throw new DomainException(
                    userMessage: "Referenced subscription not found",
                    logMessage: $"Subscription {subscriptionId} from PaymentSession not found",
                    errorCode: "SUBSCRIPTION_NOT_FOUND",
                    statusCode: StatusCodes.NotFoundExceptionCode);
            }

            // Get FMTClass for fulfillment
            var fmtClass = await _fmtClassRepository.GetByIdAsync(existingSubscription.FMTClassId);
            if (fmtClass == null)
            {
                throw new DomainException(
                    userMessage: "FMT Class not found for subscription",
                    logMessage: $"FMTClass {existingSubscription.FMTClassId} not found",
                    errorCode: "FMT_CLASS_NOT_FOUND",
                    statusCode: StatusCodes.NotFoundExceptionCode);
            }

            // Trigger fulfillment for existing subscription (handles upgrade/installment)
            var tin = request.TIN ?? string.Empty;
            subscriptionId = await _fulfillmentService.FulfillTaxPlanSubscriptionPaymentAsync(
                paymentSession.Id,
                paymentSession.UserId,
                subscriptionId,
                fmtClass.Id,
                paymentSession.PlanType,
                existingSubscription.TaxYear,
                tin,
                paymentSession.InstallmentNumber,
                paymentSession.ExpectedAmount);

            fulfillmentStatus = "EXISTING_SUBSCRIPTION_UPDATED";
            message = $"Existing subscription {subscriptionId} updated successfully";
        }
        else if (paymentSession.ServiceIntentId.HasValue)
        {
            // Create new subscription from service intent
            var tin = request.TIN ?? string.Empty;
            subscriptionId = await _fulfillmentService.FulfillServiceIntentPaymentAsync(
                paymentSession.Id,
                paymentSession.ServiceIntentId.Value,
                paymentSession.UserId,
                tin,
                paymentSession.ExpectedAmount);

            if (subscriptionId.HasValue)
            {
                paymentSession.SubscriptionId = subscriptionId;
                await _paymentSessionRepository.UpdateAsync(paymentSession);
            }

            fulfillmentStatus = "NEW_SUBSCRIPTION_CREATED";
            message = $"New subscription {subscriptionId} created from ServiceIntent";
        }
        else if (paymentSession.ServiceType == ServiceType.TaxReturns)
        {
            // Tax plan flow without ServiceIntent - need FMTClass info
            // This requires metadata that would have been passed during initialization
            throw new DomainException(
                userMessage: "Cannot fulfill payment without ServiceIntent or existing Subscription. Please provide additional context.",
                logMessage: $"PaymentSession {request.PaymentReference} has no ServiceIntentId or SubscriptionId",
                errorCode: "INSUFFICIENT_FULFILLMENT_DATA",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }
        else
        {
            throw new DomainException(
                userMessage: "Payment session does not have fulfillment data",
                logMessage: $"PaymentSession {request.PaymentReference} cannot be fulfilled - no ServiceIntentId or SubscriptionId",
                errorCode: "NO_FULFILLMENT_DATA",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var transactions = await _transactionRepository.GetByPaymentSessionIdAsync(paymentSession.Id);
        var transaction = transactions.Where(x => x.PaymentSessionId == paymentSession.Id).FirstOrDefault();
        if (transaction != null && !transaction.SubscriptionId.HasValue)
        {
            transaction.SubscriptionId = subscriptionId;
            await _transactionRepository.UpdateAsync(transaction);
        }

        // Handle coupon code usage increment if applicable
        if (!string.IsNullOrWhiteSpace(paymentSession.CouponCode))
        {
            try
            {
                var coupon = await _couponCodeRepository.GetByCodeAsync(paymentSession.CouponCode, cancellationToken);
                if (coupon != null)
                {
                    if (!coupon.MaxUsage.HasValue || coupon.CurrentUsageCount < coupon.MaxUsage.Value)
                    {
                        coupon.CurrentUsageCount += 1;
                        await _couponCodeRepository.UpdateAsync(coupon);
                        _logger.LogInfo("Coupon {CouponCode} usage incremented during manual fulfillment", paymentSession.CouponCode);
                    }
                    else
                    {
                        _logger.LogWarning("Coupon {CouponCode} already at max usage during manual fulfillment", paymentSession.CouponCode);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Failed to increment coupon usage for {paymentSession.CouponCode} during manual fulfillment: {ex.Message}");
            }
        }

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.ADMIN_MANUAL_FULFILLMENT,
            request.AdminUserId,
            null,
            null,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Warning);

        _logger.LogInfo("Manual fulfillment completed for PaymentReference: {PaymentReference}. Status: {Status}, SubscriptionId: {SubscriptionId}", request.PaymentReference, fulfillmentStatus, subscriptionId);
        return new ManualFulfillPaymentResult
        {
            PaymentSessionId = paymentSession.Id,
            PaymentReference = request.PaymentReference,
            SubscriptionId = subscriptionId,
            FulfillmentStatus = fulfillmentStatus,
            Message = message
        };
    }
}

