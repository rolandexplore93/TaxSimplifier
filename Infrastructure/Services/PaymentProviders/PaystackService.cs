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
using System.Text.Json.Serialization;

namespace Infrastructure.Services.PaymentProviders;

public class PaystackService : IPaymentProviderService
{
    private readonly HttpClient _httpClient;
    private readonly PaystackSettings _settings;
    private readonly ILoggerManager _logger;

    public PaystackService(
        IHttpClientFactory httpClientFactory,
        IOptions<PaymentSettings> paymentSettings,
        ILoggerManager logger)
    {
        _httpClient = httpClientFactory.CreateClient("Paystack");
        _settings = paymentSettings.Value.Paystack;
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
            var amountInKobo = (int)(amount * 100);

            var requestBody = new
            {
                email,
                amount = amountInKobo,
                currency,
                reference,
                callback_url = callbackUrl,
                metadata
            };

            var content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync("/transaction/initialize", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            _logger.LogInfo("Paystack initialization response: {Response}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Paystack initialization failed: {Response}", responseContent);
                return new PaymentInitializationResponse { Success = false };
            }

            var result = JsonSerializer.Deserialize<PaystackInitializeResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Status == true && result.Data != null)
            {
                return new PaymentInitializationResponse
                {
                    Success = true,
                    PaymentReference = reference,
                    AuthorizationUrl = result.Data.AuthorizationUrl,
                    AccessCode = result.Data.AccessCode,
                    ProviderReference = result.Data.Reference
                };
            }

            return new PaymentInitializationResponse { Success = false };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error initializing Paystack payment", ex);
            return new PaymentInitializationResponse { Success = false };
        }
    }

    public async Task<PaymentVerificationResponse> VerifyPaymentAsync(string reference)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/transaction/verify/{reference}");
            var responseContent = await response.Content.ReadAsStringAsync();

            //_logger.LogInfo("Paystack verification response: {Response}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Paystack verification failed: {Response}", responseContent);
                return new PaymentVerificationResponse { Success = false };
            }

            var result = JsonSerializer.Deserialize<PaystackVerifyResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Status == true && result.Data != null)
            {
                return new PaymentVerificationResponse
                {
                    Success = true,
                    Status = result.Data.Status,
                    Amount = result.Data.Amount / 100m,
                    Currency = result.Data.Currency,
                    Reference = result.Data.Reference,
                    CustomerEmail = result.Data.Customer?.Email ?? string.Empty,
                    PaidAt = result.Data.PaidAt,
                    Channel = result.Data.Channel
                };
            }

            return new PaymentVerificationResponse { Success = false };
        }
        catch (Exception ex)
        {
            _logger.LogError("Error verifying Paystack payment", ex);
            return new PaymentVerificationResponse { Success = false };
        }
    }

    public bool VerifyWebhookSignature(string payload, string signature)
    {
        try
        {
            var hash = ComputeHmacSha512Hash(_settings.SecretKey, payload);
            return hash.Equals(signature, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex)
        {
            _logger.LogError("Error verifying Paystack webhook signature", ex);
            return false;
        }
    }

    public ProviderChannel GetProviderChannel()
    {
        return ProviderChannel.Paystack;
    }

    private string ComputeHmacSha512Hash(string secret, string message)
    {
        var encoding = new UTF8Encoding();
        var keyBytes = encoding.GetBytes(secret);
        var messageBytes = encoding.GetBytes(message);

        using var hmac = new HMACSHA512(keyBytes);
        var hashBytes = hmac.ComputeHash(messageBytes);
        return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
    }

    private class PaystackInitializeResponse
    {
        public bool Status { get; set; }
        public string Message { get; set; }
        public PaystackInitializeData Data { get; set; }
    }

    private class PaystackInitializeData
    {
        [JsonPropertyName("authorization_url")]
        public string AuthorizationUrl { get; set; }

        [JsonPropertyName("access_code")]
        public string AccessCode { get; set; }

        [JsonPropertyName("reference")]
        public string Reference { get; set; }
    }

    private class PaystackVerifyResponse
    {
        public bool Status { get; set; }
        public string Message { get; set; }
        public PaystackTransactionData Data { get; set; }
    }

    private class PaystackTransactionData
    {
        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("reference")]
        public string Reference { get; set; }

        [JsonPropertyName("amount")]
        public int Amount { get; set; }

        [JsonPropertyName("currency")]
        public string Currency { get; set; }

        [JsonPropertyName("paid_at")]
        public DateTime PaidAt { get; set; }

        [JsonPropertyName("channel")]
        public string Channel { get; set; }

        [JsonPropertyName("customer")]
        public PaystackCustomer Customer { get; set; }
    }

    private class PaystackCustomer
    {
        [JsonPropertyName("email")]
        public string Email { get; set; }
    }
}
