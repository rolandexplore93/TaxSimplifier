using Application.Common.Logging;
using Application.DTOs.Payment;
using Application.Interfaces;
using Application.Settings;
using Domain.Enums;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Infrastructure.Services.PaymentProviders;

public class FlutterwaveService : IPaymentProviderService
{
    private readonly HttpClient _httpClient;
    private readonly FlutterwaveSettings _settings;
    private readonly ILoggerManager _logger;

    public FlutterwaveService(
        IHttpClientFactory httpClientFactory,
        IOptions<PaymentSettings> paymentSettings,
        ILoggerManager logger)
    {
        _httpClient = httpClientFactory.CreateClient("Flutterwave");
        _settings = paymentSettings.Value.Flutterwave;
        _logger = logger;

        _httpClient.BaseAddress = new Uri(_settings.BaseUrl);
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _settings.SecretKey);
    }

    public async Task<PaymentInitializationResponse> InitializePaymentAsync(
        string email,
        decimal amount,
        string currency,
        string reference,
        string callbackUrl,
        Dictionary<string, string>? metadata = null)
    {
        try
        {
            var requestBody = new
            {
                tx_ref = reference,
                amount,
                currency,
                redirect_url = callbackUrl,
                customer = new
                {
                    email
                },
                customizations = new
                {
                    title = "Tax Filing Subscription",
                    description = "Payment for tax filing service"
                },
                meta = metadata
            };

            var content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync("/payments", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            _logger.LogInfo("Flutterwave initialization response: {Response}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Flutterwave initialization failed: {Response}", responseContent);
                return new PaymentInitializationResponse { Success = false };
            }

            var result = JsonSerializer.Deserialize<FlutterwaveInitializeResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Status == "success" && result.Data != null)
            {
                return new PaymentInitializationResponse
                {
                    Success = true,
                    PaymentReference = reference,
                    AuthorizationUrl = result.Data.Link,
                    AccessCode = string.Empty,
                    ProviderReference = reference
                };
            }

            return new PaymentInitializationResponse { Success = false };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error initializing Flutterwave payment", ex);
            return new PaymentInitializationResponse { Success = false };
        }
    }

    public async Task<PaymentVerificationResponse> VerifyPaymentAsync(string reference)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/transactions/verify_by_reference?tx_ref={reference}");
            var responseContent = await response.Content.ReadAsStringAsync();

            _logger.LogInfo("Flutterwave verification response: {Response}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Flutterwave verification failed: {Response}", responseContent);
                return new PaymentVerificationResponse { Success = false };
            }

            var result = JsonSerializer.Deserialize<FlutterwaveVerifyResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Status == "success" && result.Data != null)
            {
                return new PaymentVerificationResponse
                {
                    Success = true,
                    Status = result.Data.Status,
                    Amount = result.Data.Amount,
                    Currency = result.Data.Currency,
                    Reference = result.Data.TxRef,
                    CustomerEmail = result.Data.Customer?.Email ?? string.Empty,
                    PaidAt = result.Data.CreatedAt,
                    Channel = result.Data.PaymentType
                };
            }

            return new PaymentVerificationResponse { Success = false };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error verifying Flutterwave payment", ex);
            return new PaymentVerificationResponse { Success = false };
        }
    }

    public bool VerifyWebhookSignature(string payload, string signature)
    {
        try
        {
            var hash = ComputeHash(_settings.WebhookSecret);
            return hash.Equals(signature, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _logger.LogError("Error verifying Flutterwave webhook signature", ex);
            return false;
        }
    }

    public ProviderChannel GetProviderChannel()
    {
        return ProviderChannel.Flutterwave;
    }

    private string ComputeHash(string input)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
        return BitConverter.ToString(bytes).Replace("-", "").ToLower();
    }

    private class FlutterwaveInitializeResponse
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public FlutterwaveInitializeData Data { get; set; }
    }

    private class FlutterwaveInitializeData
    {
        public string Link { get; set; }
    }

    private class FlutterwaveVerifyResponse
    {
        public string Status { get; set; }
        public string Message { get; set; }
        public FlutterwaveTransactionData Data { get; set; }
    }

    private class FlutterwaveTransactionData
    {
        public string Status { get; set; }
        public string TxRef { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public DateTime CreatedAt { get; set; }
        public string PaymentType { get; set; }
        public FlutterwaveCustomer Customer { get; set; }
    }

    private class FlutterwaveCustomer
    {
        public string Email { get; set; }
    }
}
