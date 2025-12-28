namespace Application.Settings;

public class PaymentSettings
{
    public PaystackSettings Paystack { get; set; } = new();
    public FlutterwaveSettings Flutterwave { get; set; } = new();
    public StripeSettings Stripe { get; set; } = new();
    public string DefaultProvider { get; set; } = "Paystack";
    public string CallbackUrl { get; set; } = string.Empty;
    public decimal VATRate { get; set; } = 7.5m;
}

public class PaystackSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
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
