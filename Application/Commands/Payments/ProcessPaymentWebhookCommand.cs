using Application.Common.Logging;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.Globalization;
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
    private readonly IVATRemittanceRepository _vatRemittanceRepository;

    public ProcessPaymentWebhookCommandHandler(
        IPaymentSessionRepository paymentSessionRepository,
        ITransactionRepository transactionRepository,
        IPaymentProviderFactory paymentProviderFactory,
        IPaymentFulfillmentService fulfillmentService,
        IAuditService auditService,
        ILoggerManager logger,
        ICouponCodeRepository couponCodeRepository,
        IVATRemittanceRepository vatRemittanceRepository)
    {
        _paymentSessionRepository = paymentSessionRepository;
        _transactionRepository = transactionRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _fulfillmentService = fulfillmentService;
        _auditService = auditService;
        _logger = logger;
        _couponCodeRepository = couponCodeRepository;
        _vatRemittanceRepository = vatRemittanceRepository;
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

            // Paystack webhook data.reference contains OUR PaymentReference (what we sent during initialization)
            // data.id contains the Paystack transaction ID (provider's reference)
            var paymentReference = webhookData.Data.Reference;
            var providerTransactionId = webhookData.Data.Id.ToString();

            if (string.IsNullOrWhiteSpace(paymentReference))
            {
                _logger.LogWarning("Webhook data.reference is null or empty");
                return false;
            }

            var paymentSession = await _paymentSessionRepository.GetByPaymentReferenceAsync(paymentReference);
            if (paymentSession == null)
            {
                paymentSession = await _paymentSessionRepository.GetByProviderReferenceAsync(paymentReference);
            }

            if (paymentSession == null)
            {
                _logger.LogWarning("PaymentSession not found for PaymentReference: {Reference}", paymentReference);
                return false;
            }

            // AMOUNT VALIDATION: Block fulfillment if amount doesn't match to prevent financial loss
            var amountPaidInKobo = webhookData.Data.Amount;
            var amountPaid = amountPaidInKobo / 100m;

            if (Math.Abs(amountPaid - paymentSession.FinalAmount) > 0.01m)
            {
                _logger.LogWarning("User {UserId}: BLOCKED: Amount mismatch for {PaymentReference}. Expected: {Expected}, Received: {Received}. Marking as FAILED.",
                    paymentSession.UserId, paymentSession.PaymentReference, paymentSession.FinalAmount, amountPaid);

                paymentSession.PaymentStatus = PaymentStatus.Failed;
                paymentSession.ErrorCode = "AMOUNT_MISMATCH";
                paymentSession.ErrorMessage = $"Expected {paymentSession.FinalAmount:F2} but received {amountPaid:F2}";
                await _paymentSessionRepository.UpdateAsync(paymentSession);
                return true; // Return true so webhook controller returns 200 to Paystack
            }
            if (webhookData.Data.Currency?.ToUpper() != "NGN")
            {
                _logger.LogWarning("User {UserId}: BLOCKED: Invalid currency for {PaymentReference}: {Currency}. Expected NGN. Marking as FAILED.",
                    paymentSession.UserId, paymentSession.PaymentReference, webhookData.Data.Currency);

                paymentSession.PaymentStatus = PaymentStatus.Failed;
                paymentSession.ErrorCode = "INVALID_CURRENCY";
                paymentSession.ErrorMessage = $"Expected NGN but received {webhookData.Data.Currency}";
                await _paymentSessionRepository.UpdateAsync(paymentSession);
                return true;
            }

            // ATOMIC IDEMPOTENCY CHECK using EF's concurrency token pattern: Try to mark as successful atomically
            // This prevents race conditions when Paystack sends multiple webhook retries simultaneously
            var wasUpdated = await _paymentSessionRepository.TryMarkAsSuccessfulAsync(paymentSession.Id, providerTransactionId);

            if (!wasUpdated)
            {
                // Another request already processed this payment - return success to stop Paystack retries
                _logger.LogInfo("User {UserId}: PaymentSession {PaymentReference} already processed by another request. Skipping (idempotency).", paymentSession.UserId, paymentSession.PaymentReference);
                return true;
            }

            _logger.LogInfo("User {UserId}: PaymentSession {PaymentReference} marked as successful. Processing fulfillment...", paymentSession.UserId, paymentSession.PaymentReference);
            var transaction = new Transaction
            {
                Id = UUID.CreateVersion7(),
                PaymentSessionId = paymentSession.Id,
                UserId = paymentSession.UserId,
                TransactionType = TransactionType.Payment,
                PaymentForService = paymentSession.PaymentForService,
                ServiceType = paymentSession.ServiceType,
                ServiceIntentId = paymentSession.ServiceIntentId,
                ProviderReference = providerTransactionId,
                SubtotalAmount = paymentSession.SubtotalAmount,
                VATAmount = paymentSession.VATAmount,
                ExpectedAmount = paymentSession.ExpectedAmount,
                DiscountAmount = paymentSession.DiscountAmount,
                FinalAmount = paymentSession.FinalAmount,
                CouponCode = paymentSession.CouponCode,
                InstallmentNumber = paymentSession.InstallmentNumber,
                Currency = paymentSession.Currency,
                Status = TransactionStatus.Success,
                PaidAt = DateTime.UtcNow,
                ProviderPayload = request.Payload,
                CreatedAt = DateTime.UtcNow
            };

            await _transactionRepository.CreateAsync(transaction);

            _logger.LogInfo("User {UserId}: Transaction {TransactionId} created for PaymentSession {PaymentReference}", paymentSession.UserId, transaction.Id, paymentSession.PaymentReference);

            // Fulfill based on payment type and capture the SubscriptionId
            Guid? subscriptionId = paymentSession.SubscriptionId; // May already be set for existing subscription payments

            if (paymentSession.ServiceIntentId.HasValue)
            {
                // ServiceIntent flow (from registration page) - creates new subscription
                string? businessName = null;
                webhookData.Data.Metadata?.TryGetValue("business_name", out businessName);
                businessName = businessName?.Trim();

                subscriptionId = await _fulfillmentService.FulfillServiceIntentPaymentAsync(
                    paymentSession.Id,
                    paymentSession.ServiceIntentId.Value,
                    paymentSession.UserId,
                    businessName,
                    paymentSession.ExpectedAmount);
            }
            else if (paymentSession.PaymentForService == PaymentForService.TaxProfileActivation)
            {
                // TPN activating tax profile for their TPC
                await FulfillTaxProfileActivationFromMetadataAsync(paymentSession, webhookData.Data.Metadata);
            }
            else if (paymentSession.ServiceType == ServiceType.TaxReturns)
            {
                // Tax plan subscription flow (from InitializeTaxPlanPaymentCommand)
                subscriptionId = await FulfillTaxPlanPaymentFromMetadataAsync(paymentSession, webhookData.Data.Metadata, amountPaid);
            }
            else if (paymentSession.ServiceType == ServiceType.VATRemittance)
            {
                // VAT Remittance flow (from InitializeVATRemittancePaymentCommand)
                await FulfillVATRemittancePaymentAsync(paymentSession, webhookData.Data.Metadata);
            }

            // Update PaymentSession and Transaction with SubscriptionId if it was created/returned
            if (subscriptionId.HasValue)
            {
                if (!paymentSession.SubscriptionId.HasValue || paymentSession.SubscriptionId != subscriptionId)
                {
                    paymentSession.SubscriptionId = subscriptionId;
                    await _paymentSessionRepository.UpdateAsync(paymentSession);
                    _logger.LogInfo("User {UserId}: PaymentSession {PaymentReference} updated with SubscriptionId {SubscriptionId}", paymentSession.UserId, paymentSession.PaymentReference, subscriptionId);
                }

                transaction.SubscriptionId = subscriptionId;
                await _transactionRepository.UpdateAsync(transaction);
                _logger.LogInfo("User {UserId}: Transaction {TransactionId} updated with SubscriptionId {SubscriptionId}", paymentSession.UserId, transaction.Id, subscriptionId);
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
                            _logger.LogWarning("User {UserId}: Coupon {Coupon} reached max usage at webhook finalize", paymentSession.UserId, paymentSession.CouponCode);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("User {UserId}: Failed to finalize coupon usage for {Coupon}: {ErrorMessage}", paymentSession.UserId, paymentSession.CouponCode, ex.Message);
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
                $"Payment reference: {paymentSession.PaymentReference}, Amount: {paymentSession.FinalAmount}",
                AuditSeverity.Information);

            _logger.LogInfo("User {UserId}: Webhook processed successfully for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error processing webhook", ex);
            return false;
        }
    }

    private async Task<Guid?> FulfillTaxPlanPaymentFromMetadataAsync(PaymentSession paymentSession, Dictionary<string, string>? metadata, decimal amountPaid)
    {
        if (metadata == null)
        {
            _logger.LogWarning("User {UserId}: No metadata available for tax plan payment fulfillment. PaymentReference: {PaymentReference}",
                paymentSession.UserId, paymentSession.PaymentReference);
            return null;
        }

        // Parse required metadata fields
        if (!metadata.TryGetValue("fmt_class_id", out var fmtClassIdStr) || !Guid.TryParse(fmtClassIdStr, out var fmtClassId))
        {
            _logger.LogWarning("User {UserId}: Missing or invalid fmt_class_id in metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return null;
        }

        if (!metadata.TryGetValue("tax_year", out var taxYearStr) || !int.TryParse(taxYearStr, out var taxYear))
        {
            _logger.LogWarning("User {UserId}: Missing or invalid tax_year in metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return null;
        }

        // Parse optional fields
        Guid? subscriptionId = null;
        if (metadata.TryGetValue("subscription_id", out var subscriptionIdStr) &&
            !string.IsNullOrWhiteSpace(subscriptionIdStr) &&
            Guid.TryParse(subscriptionIdStr, out var parsedSubscriptionId))
        {
            subscriptionId = parsedSubscriptionId;
        }

        // Use SubscriptionId from PaymentSession if available (more reliable)
        subscriptionId ??= paymentSession.SubscriptionId;

        metadata.TryGetValue("business_name", out var businessName);
        businessName = businessName?.Trim();

        // Call fulfillment service with SERVICE VALUE (ExpectedAmount), not cash paid
        // ExpectedAmount = per-installment service amount before discounts
        // This ensures SubscriptionBilling tracks service fulfillment, not actual cash flow
        var serviceValue = paymentSession.ExpectedAmount;

        var resultSubscriptionId = await _fulfillmentService.FulfillTaxPlanSubscriptionPaymentAsync(
            paymentSession.Id,
            paymentSession.UserId,
            subscriptionId,
            fmtClassId,
            paymentSession.PlanType,
            taxYear,
            businessName,
            paymentSession.InstallmentNumber,
            serviceValue);

        _logger.LogInfo("User {UserId}: Tax plan subscription payment fulfilled for PaymentReference: {PaymentReference}, SubscriptionId: {SubscriptionId}, ServiceValue: {ServiceValue}",
            paymentSession.UserId, paymentSession.PaymentReference, resultSubscriptionId, serviceValue);

        return resultSubscriptionId;
    }

    private async Task FulfillVATRemittancePaymentAsync(PaymentSession paymentSession, Dictionary<string, string>? metadata)
    {
        if (metadata == null)
        {
            _logger.LogWarning("User {UserId}: No metadata for VAT remittance fulfillment. PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        if (!metadata.TryGetValue("tax_filing_case_id", out var taxFilingCaseIdStr) || !Guid.TryParse(taxFilingCaseIdStr, out var taxFilingCaseId))
        {
            _logger.LogWarning("User {UserId}: Missing or invalid tax_filing_case_id in VAT remittance metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        if (!metadata.TryGetValue("tax_year", out var taxYearStr) || !int.TryParse(taxYearStr, out var taxYear))
        {
            _logger.LogWarning("User {UserId}: Missing or invalid tax_year in VAT remittance metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        if (!metadata.TryGetValue("months", out var monthsCsv) || string.IsNullOrWhiteSpace(monthsCsv))
        {
            _logger.LogWarning("User {UserId}: Missing months in VAT remittance metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        var monthNumbers = monthsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(m => int.TryParse(m.Trim(), out var n) ? (int?)n : null)
            .Where(n => n.HasValue)
            .Select(n => n!.Value)
            .Distinct()
            .ToList();

        if (monthNumbers.Count == 0)
        {
            _logger.LogWarning("User {UserId}: No valid month numbers parsed from metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        // Determine new status based on payment type
        var isOverdue = paymentSession.PaymentForService == PaymentForService.VATRemittanceOverdue;
        var newStatus = isOverdue ? VATRemittanceStatus.ProcessingOverdue : VATRemittanceStatus.Processing;

        var allRemittances = (await _vatRemittanceRepository.GetByTaxFilingCaseAndYearAsync(taxFilingCaseId, taxYear))
            .ToDictionary(r => r.VatMonth);

        var updatedCount = 0;
        foreach (var month in monthNumbers)
        {
            if (!allRemittances.TryGetValue(month, out var remittance))
            {
                _logger.LogWarning("User {UserId}: VATRemittance row not found for TaxFilingCase {CaseId} year {Year} month {Month}", paymentSession.UserId, taxFilingCaseId, taxYear, month);
                continue;
            }

            // Only update if still NotStarted — prevent overwriting a manually updated status
            if (remittance.VATRemittanceStatus != VATRemittanceStatus.NotStarted)
            {
                _logger.LogInfo("User {UserId}: Skipping month {Month} — already in status {Status}", paymentSession.UserId, month, remittance.VATRemittanceStatus);
                continue;
            }

            remittance.VATRemittanceStatus = newStatus;
            remittance.UpdatedAt = DateTime.UtcNow;
            remittance.LastUpdatedBy = paymentSession.UserId;
            await _vatRemittanceRepository.UpdateAsync(remittance);
            updatedCount++;
        }

        _logger.LogInfo("User {UserId}: VAT remittance fulfilled for PaymentReference: {PaymentReference}. Updated {Count} month(s) to {Status}.", paymentSession.UserId, paymentSession.PaymentReference, updatedCount, newStatus);
    }

    private async Task FulfillTaxProfileActivationFromMetadataAsync(PaymentSession paymentSession, Dictionary<string, string>? metadata)
    {
        if (metadata == null)
        {
            _logger.LogWarning("TPN {UserId}: No metadata for tax profile activation fulfillment. PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        if (!metadata.TryGetValue("tax_filing_case_ids", out var caseIdsCsv) || string.IsNullOrWhiteSpace(caseIdsCsv))
        {
            _logger.LogWarning("TPN {UserId}: Missing tax_filing_case_ids in metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        var taxFilingCaseIds = caseIdsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => Guid.TryParse(id.Trim(), out var parsed) ? (Guid?)parsed : null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        if (taxFilingCaseIds.Count == 0)
        {
            _logger.LogWarning("TPN {UserId}: No valid tax filing case ids parsed from metadata for PaymentReference: {PaymentReference}", paymentSession.UserId, paymentSession.PaymentReference);
            return;
        }

        decimal pricePerProfile = 0m;
        if (metadata.TryGetValue("price_per_profile", out var pricePerProfileStr))
        {
            decimal.TryParse(pricePerProfileStr, NumberStyles.Number, CultureInfo.InvariantCulture, out pricePerProfile);
        }

        await _fulfillmentService.FulfillTaxProfileActivationPaymentAsync(
            paymentSession.Id,
            paymentSession.UserId,
            taxFilingCaseIds,
            pricePerProfile);

        _logger.LogInfo("TPN {UserId}: Tax profile activation fulfilled for PaymentReference: {PaymentReference}, Profiles: {Count}", paymentSession.UserId, paymentSession.PaymentReference, taxFilingCaseIds.Count);
    }

    private class PaystackWebhookPayload
    {
        public string Event { get; set; }
        public PaystackWebhookData Data { get; set; }
    }

    private class PaystackWebhookData
    {
        public long Id { get; set; }
        public string Reference { get; set; }
        public int Amount { get; set; }
        public string Currency { get; set; }
        public string Status { get; set; }
        public Dictionary<string, string>? Metadata { get; set; }
    }
}
