namespace Application.DTOs.Payment;

public class PaymentInitializationResponse
{
    public bool Success { get; set; }
    public string PaymentReference { get; set; }
    public string AuthorizationUrl { get; set; }
    public string AccessCode { get; set; }
    public string ProviderReference { get; set; }
}

public class PaymentVerificationResponse
{
    public bool Success { get; set; }
    public string Status { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; }
    public string Reference { get; set; }
    public string CustomerEmail { get; set; }
    public DateTime PaidAt { get; set; }
    public string Channel { get; set; }
}

public class WebhookPayload
{
    public string Event { get; set; }
    public object Data { get; set; }
}
