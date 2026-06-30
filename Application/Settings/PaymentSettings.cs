namespace Application.Settings;

using Domain.Enums;

public class PaymentSettings
{
    public PaystackSettings Paystack { get; set; } = new();
    public FlutterwaveSettings Flutterwave { get; set; } = new();
    public StripeSettings Stripe { get; set; } = new();
    public string DefaultProvider { get; set; } = "Paystack";
    public string CallbackUrl { get; set; } = string.Empty;
    public decimal VATRate { get; set; } = 7.5m;
    public decimal TaxProfileActivationPrice { get; set; } = 5000m;
    public decimal MinimumAmount { get; set; } = 50m;
    public string Currency { get; set; } = "NGN";

    public ProviderChannel GetDefaultProviderChannel()
    {
        if (string.IsNullOrWhiteSpace(DefaultProvider))
            throw new InvalidOperationException("Payment provider is not configured.");

        if (!Enum.TryParse<ProviderChannel>(DefaultProvider, ignoreCase: true, out var channel))
            throw new InvalidOperationException($"Payment provider '{DefaultProvider}' is not supported.");

        return channel;
    }
}

public class PaystackSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.paystack.co";
}

public class FlutterwaveSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.flutterwave.com/v3";
}

public class StripeSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.stripe.com/v1";
}
