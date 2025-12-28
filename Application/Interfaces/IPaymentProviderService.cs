using Application.DTOs.Payment;
using Domain.Enums;

namespace Application.Interfaces;

public interface IPaymentProviderService
{
    Task<PaymentInitializationResponse> InitializePaymentAsync(
        string email,
        decimal amount,
        string currency,
        string reference,
        string callbackUrl,
        Dictionary<string, string>? metadata = null);

    Task<PaymentVerificationResponse> VerifyPaymentAsync(string reference);

    bool VerifyWebhookSignature(string payload, string signature);

    ProviderChannel GetProviderChannel();
}
