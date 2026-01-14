using Application.Common.Logging;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.Text.Json;

namespace Application.Commands.Payments;

public class ProcessPaymentWebhookCommand : IRequest<bool>
{
    public ProviderChannel ProviderChannel { get; set; }
    public string Payload { get; set; }
    public string Signature { get; set; }
}

public class ProcessPaymentWebhookCommandValidator : AbstractValidator<ProcessPaymentWebhookCommand>
{
    public ProcessPaymentWebhookCommandValidator()
    {
        RuleFor(x => x.Payload)
            .NotEmpty().WithMessage("Payload is required");

        RuleFor(x => x.Signature)
            .NotEmpty().WithMessage("Signature is required");
    }
}

public class ProcessPaymentWebhookCommandHandler : IRequestHandler<ProcessPaymentWebhookCommand, bool>
{
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IPaymentProviderFactory _paymentProviderFactory;
    private readonly IPaymentFulfillmentService _fulfillmentService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ICouponCodeRepository _couponCodeRepository;

    public ProcessPaymentWebhookCommandHandler(
        IPaymentSessionRepository paymentSessionRepository,
        ITransactionRepository transactionRepository,
        IPaymentProviderFactory paymentProviderFactory,
        IPaymentFulfillmentService fulfillmentService,
        IAuditService auditService,
        ILoggerManager logger,
        ICouponCodeRepository couponCodeRepository)
    {
        _paymentSessionRepository = paymentSessionRepository;
        _transactionRepository = transactionRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _fulfillmentService = fulfillmentService;
        _auditService = auditService;
        _logger = logger;
        _couponCodeRepository = couponCodeRepository;
    }

    public async Task<bool> Handle(ProcessPaymentWebhookCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var provider = _paymentProviderFactory.GetProvider(request.ProviderChannel);

            var isValidSignature = provider.VerifyWebhookSignature(request.Payload, request.Signature);
            if (!isValidSignature)
            {
                _logger.LogWarning("Invalid webhook signature from {Provider}", request.ProviderChannel);
                return false;
            }

            var webhookData = JsonSerializer.Deserialize<PaystackWebhookPayload>(request.Payload, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (webhookData?.Event != "charge.success")
            {
                _logger.LogInfo("Ignoring webhook event: {Event}", webhookData?.Event);
                return true;
            }

            if (webhookData.Data == null)
            {
                _logger.LogWarning("Webhook data is null");
                return false;
            }

            var providerReference = webhookData.Data.Reference;
            var paymentSession = await _paymentSessionRepository.GetByProviderReferenceAsync(providerReference);

            if (paymentSession == null)
            {
                _logger.LogWarning("PaymentSession not found for ProviderReference: {Reference}", providerReference);
                return false;
            }

            if (paymentSession.PaymentStatus == PaymentStatus.Successful)
            {
                _logger.LogInfo("PaymentSession {PaymentReference} already processed. Skipping (idempotency).", paymentSession.PaymentReference);
                return true;
            }

            var amountPaidInKobo = webhookData.Data.Amount;
            var amountPaid = amountPaidInKobo / 100m;

            if (Math.Abs(amountPaid - paymentSession.FinalAmount) > 0.01m)
            {
                _logger.LogWarning("Amount mismatch. Expected: {Expected}, Received: {Received}",
                    paymentSession.FinalAmount, amountPaid);
                return false;
            }

            if (webhookData.Data.Currency?.ToUpper() != "NGN")
            {
                _logger.LogWarning("Invalid currency: {Currency}. Expected NGN.", webhookData.Data.Currency);
                return false;
            }

            paymentSession.PaymentStatus = PaymentStatus.Successful;
            paymentSession.PaidAt = DateTime.UtcNow;
            await _paymentSessionRepository.UpdateAsync(paymentSession);

            var transaction = new Transaction
            {
                Id = UUID.CreateVersion7(),
                PaymentSessionId = paymentSession.Id,
                UserId = paymentSession.UserId,
                TransactionType = TransactionType.Payment,
                PaymentForService = paymentSession.PaymentForService,
                ServiceType = paymentSession.ServiceType,
                ServiceIntentId = paymentSession.ServiceIntentId,
                ProviderReference = providerReference,
                SubtotalAmount = paymentSession.SubtotalAmount,
                VATAmount = paymentSession.VATAmount,
                ExpectedAmount = paymentSession.ExpectedAmount,
                DiscountAmount = paymentSession.DiscountAmount,
                FinalAmount = paymentSession.FinalAmount,
                CouponCode = paymentSession.CouponCode,
                InstallmentNumber = paymentSession.InstallmentNumber,
                Currency = paymentSession.Currency,
                Status = "Success",
                PaidAt = DateTime.UtcNow,
                ProviderPayload = request.Payload,
                CreatedAt = DateTime.UtcNow
            };

            await _transactionRepository.CreateAsync(transaction);

            _logger.LogInfo("Transaction {TransactionId} created for PaymentSession {PaymentReference}",
                transaction.Id, paymentSession.PaymentReference);

            if (paymentSession.ServiceIntentId.HasValue)
            {
                await _fulfillmentService.FulfillServiceIntentPaymentAsync(
                    paymentSession.Id,
                    paymentSession.ServiceIntentId.Value,
                    paymentSession.UserId);
            }

            // Finalize coupon usage count on successful payment
            if (!string.IsNullOrWhiteSpace(paymentSession.CouponCode))
            {
                try
                {
                    var coupon = await _couponCodeRepository.GetByCodeAsync(paymentSession.CouponCode!, cancellationToken);
                    if (coupon != null)
                    {
                        // Re-check max usage before incrementing
                        if (!coupon.MaxUsage.HasValue || coupon.CurrentUsageCount < coupon.MaxUsage.Value)
                        {
                            coupon.CurrentUsageCount += 1;
                            await _couponCodeRepository.UpdateAsync(coupon);
                        }
                        else
                        {
                            _logger.LogWarning("Coupon {Coupon} reached max usage at webhook finalize", paymentSession.CouponCode);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to finalize coupon usage for {paymentSession.CouponCode}: {ex.Message}");
                }

                // 14/01/26 - commented out logic to incrementing coupon usage. To be revisited.
                //try
                //{
                //    var incremented = await _couponCodeRepository.TryIncrementUsageAsync(paymentSession.CouponCode!, cancellationToken);
                //    if (!incremented)
                //    {
                //        _logger.LogWarning("Failed to increment usage for coupon {Coupon} - it may have reached max usage", paymentSession.CouponCode);
                //    }
                //}
                //catch (Exception ex)
                //{
                //    _logger.LogWarning($"Failed to finalize coupon usage for {paymentSession.CouponCode}: {ex.Message}");
                //}
            }

            await _auditService.LogAsync(
                AuditActionTags.PAYMENT_COMPLETED,
                paymentSession.UserId,
                null,
                null,
                null,
                null,
                null,
                $"Payment successful: {paymentSession.PaymentReference}, Amount: {paymentSession.FinalAmount}",
                AuditSeverity.Information);

            _logger.LogInfo("Webhook processed successfully for PaymentReference: {PaymentReference}",
                paymentSession.PaymentReference);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error processing webhook", ex);
            return false;
        }
    }

    private class PaystackWebhookPayload
    {
        public string Event { get; set; }
        public PaystackWebhookData Data { get; set; }
    }

    private class PaystackWebhookData
    {
        public string Reference { get; set; }
        public int Amount { get; set; }
        public string Currency { get; set; }
        public string Status { get; set; }
    }
}
