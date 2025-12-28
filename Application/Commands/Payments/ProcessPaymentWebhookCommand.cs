using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using System.Text.Json;

namespace Application.Commands.Payments;

public class ProcessPaymentWebhookCommand : IRequest<bool>
{
    public ProviderChannel ProviderChannel { get; set; }
    public string Payload { get; set; }
    public string Signature { get; set; }
}

public class ProcessPaymentWebhookCommandHandler : IRequestHandler<ProcessPaymentWebhookCommand, bool>
{
    private readonly IPaymentSessionRepository _paymentSessionRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ISubscriptionService _subscriptionService;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IPaymentProviderFactory _paymentProviderFactory;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public ProcessPaymentWebhookCommandHandler(
        IPaymentSessionRepository paymentSessionRepository,
        ITransactionRepository transactionRepository,
        IServiceIntentRepository serviceIntentRepository,
        ISubscriptionService subscriptionService,
        IFMTClassRepository fmtClassRepository,
        IPaymentProviderFactory paymentProviderFactory,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _paymentSessionRepository = paymentSessionRepository;
        _transactionRepository = transactionRepository;
        _serviceIntentRepository = serviceIntentRepository;
        _subscriptionService = subscriptionService;
        _fmtClassRepository = fmtClassRepository;
        _paymentProviderFactory = paymentProviderFactory;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<bool> Handle(ProcessPaymentWebhookCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var provider = _paymentProviderFactory.GetProvider(request.ProviderChannel);

            if (!provider.VerifyWebhookSignature(request.Payload, request.Signature))
            {
                _logger.LogWarning("Invalid webhook signature from {Provider}", request.ProviderChannel);
                return false;
            }

            var webhookData = JsonSerializer.Deserialize<WebhookPayloadData>(request.Payload);
            if (webhookData == null || string.IsNullOrEmpty(webhookData.Event))
            {
                _logger.LogWarning("Invalid webhook payload from {Provider}", request.ProviderChannel);
                return false;
            }

            if (webhookData.Event != "charge.success" && webhookData.Event != "transaction.successful")
            {
                _logger.LogInfo("Ignoring webhook event: {Event}", webhookData.Event);
                return true;
            }

            var reference = ExtractReference(webhookData, request.ProviderChannel);
            if (string.IsNullOrEmpty(reference))
            {
                _logger.LogWarning("Could not extract payment reference from webhook");
                return false;
            }

            var paymentSession = await _paymentSessionRepository.GetByPaymentReferenceAsync(reference)
           ?? await _paymentSessionRepository.GetByProviderReferenceAsync(reference);

            if (paymentSession == null)
            {
                _logger.LogWarning("Payment session not found for reference: {Reference}", reference);
                return false;
            }

            if (paymentSession.PaymentStatus == PaymentStatus.Successful)
            {
                _logger.LogInfo("Payment already processed: {Reference}", reference);
                return true;
            }

            var verificationResponse = await provider.VerifyPaymentAsync(reference);
            if (!verificationResponse.Success || verificationResponse.Status != "success")
            {
                _logger.LogWarning("Payment verification failed for reference: {Reference}", reference);
                return false;
            }

            paymentSession.PaymentStatus = PaymentStatus.Successful;
            paymentSession.PaidAt = verificationResponse.PaidAt;
            await _paymentSessionRepository.UpdateAsync(paymentSession);

            var transaction = new Transaction
            {
                Id = UUID.CreateVersion7(),
                UserId = paymentSession.UserId,
                PaymentSessionId = paymentSession.Id,
                ProviderReference = verificationResponse.Reference,
                PaymentForService = paymentSession.PaymentForService,
                ServiceType = paymentSession.ServiceType,
                ServiceIntentId = paymentSession.ServiceIntentId,
                TransactionType = TransactionType.Payment,
                SubtotalAmount = paymentSession.SubtotalAmount,
                VATAmount = paymentSession.VATAmount,
                TotalAmount = paymentSession.TotalAmount,
                Currency = paymentSession.Currency,
                Status = "Success",
                PaidAt = verificationResponse.PaidAt,
                ProviderPayload = request.Payload,
                CreatedAt = DateTime.UtcNow
            };

            await _transactionRepository.CreateAsync(transaction);
            _logger.LogInfo("Transaction record created for payment: {Reference}", reference);

            if (paymentSession.ServiceIntentId.HasValue)
            {
                await ProcessServiceIntent(paymentSession);
            }

            await _auditService.LogAsync(
                AuditActionTags.PAYMENT_COMPLETED,
                paymentSession.UserId,
                null,
                null,
                null,
                null,
                null,
                $"Payment successful: {reference}, Amount: {paymentSession.TotalAmount}",
                AuditSeverity.Information);

            _logger.LogInfo("Payment webhook processed successfully: {Reference}", reference);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error processing payment webhook", ex);
            return false;
        }
    }

    private async Task ProcessServiceIntent(PaymentSession paymentSession)
    {
        var serviceIntent = await _serviceIntentRepository.GetByIdAsync(paymentSession.ServiceIntentId!.Value);
        if (serviceIntent == null)
        {
            _logger.LogWarning("ServiceIntent not found: {ServiceIntentId}", paymentSession.ServiceIntentId);
            return;
        }

        if (serviceIntent.ServiceType == ServiceType.TaxReturns)
        {
            await ProcessTaxReturnsSubscription(paymentSession, serviceIntent);
        }
    }

    private async Task ProcessTaxReturnsSubscription(PaymentSession paymentSession, ServiceIntent serviceIntent)
    {
        try
        {
            var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync((TaxReturnsPackageKey)serviceIntent.SelectedPackage);
            if (fmtClass == null)
            {
                _logger.LogWarning("FMTClass not found for package key: {PackageKey}", serviceIntent.SelectedPackage);
                return;
            }

            var taxYear = serviceIntent.ExpiresAt?.Year ?? DateTime.UtcNow.Year;
            var tin = "TEMP_TIN";

            await _subscriptionService.CreatePaidSubscriptionAsync(
                paymentSession.UserId,
                fmtClass.Id,
                taxYear,
                tin,
                serviceIntent.PlanType,
                paymentSession.Id,
                serviceIntent.Id);

            _logger.LogInfo("Paid subscription created for user {UserId}", paymentSession.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError("Error creating subscription after payment", ex);
            throw;
        }
    }

    private string ExtractReference(WebhookPayloadData webhookData, ProviderChannel provider)
    {
        try
        {
            var dataElement = JsonSerializer.Deserialize<JsonElement>(webhookData.Data.ToString() ?? "{}");

            return provider switch
            {
                ProviderChannel.Paystack => dataElement.GetProperty("reference").GetString() ?? string.Empty,
                ProviderChannel.Flutterwave => dataElement.GetProperty("tx_ref").GetString() ?? string.Empty,
                _ => string.Empty
            };
        }
        catch
        {
            return string.Empty;
        }
    }

    private class WebhookPayloadData
    {
        public string Event { get; set; }
        public object Data { get; set; }
    }
}
