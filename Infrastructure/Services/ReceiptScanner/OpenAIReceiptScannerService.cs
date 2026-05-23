using Application.Common.Logging;
using Application.DTOs.TaxReturn;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Services.ReceiptScanner;

public class OpenAIReceiptScannerService : IReceiptScannerService
{
    private readonly OpenAIVisionSettings _settings;
    private readonly IImagePreprocessingService _preprocessor;
    private readonly IReceiptValidationService _validator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILoggerManager _logger;

    private const string OpenAIEndpoint = "https://api.openai.com/v1/chat/completions";

    public OpenAIReceiptScannerService(
        IOptions<ReceiptScannerSettings> settings,
        IImagePreprocessingService preprocessor,
        IReceiptValidationService validator,
        IHttpClientFactory httpClientFactory,
        ILoggerManager logger)
    {
        _settings = settings.Value.OpenAI
            ?? throw new DomainException(
                userMessage: "Receipt scanning service is temporarily unavailable. Please try again later.",
                logMessage: "OpenAI Vision settings are not configured.",
                errorCode: ErrorCodes.ReceiptScanFailed,
                statusCode: StatusCodes.ServiceUnavailable);

        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            throw new DomainException(
                userMessage: "Receipt scanning service is temporarily unavailable. Please try again later.",
                logMessage: "OpenAI API key is not configured.",
                errorCode: ErrorCodes.ReceiptScanFailed,
                statusCode: StatusCodes.ServiceUnavailable);

        _preprocessor = preprocessor;
        _validator = validator;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<ScannedReceiptResult> ScanReceiptAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        // Preprocess: auto-rotate, resize, compress, strip metadata, Convert PDF => images
        var imageBytesList = await _preprocessor.PreprocessAsync(fileStream, fileName, cancellationToken);

        if (imageBytesList.Count == 0)
            throw new DomainException(
                userMessage: "No readable images could be extracted from the uploaded file. Please try a different file.",
                logMessage: $"No images extracted from uploaded file: {fileName}",
                errorCode: ErrorCodes.FileProcessingFailed,
                statusCode: StatusCodes.BadRequest);

        // Call OpenAI Vision
        var (result, tokensUsed) = await CallOpenAIAsync(imageBytesList, isRetry: false, cancellationToken);
        result.TokensUsed = tokensUsed;

        // Validate
        var warnings = _validator.Validate(result);

        if (warnings.Count > 0)
        {
            _logger.LogWarning("Receipt scan validation warnings (first attempt): {Warnings}", string.Join("; ", warnings));

            // Retry once with stricter prompt
            var (retryResult, retryTokens) = await CallOpenAIAsync(imageBytesList, isRetry: true, cancellationToken);
            retryResult.TokensUsed = (result.TokensUsed ?? 0) + (retryTokens ?? 0);

            var retryWarnings = _validator.Validate(retryResult);

            if (retryWarnings.Count < warnings.Count)
            {
                // Retry was better
                retryResult.Warnings = retryWarnings.Count > 0 ? retryWarnings : null;
                retryResult.IsValid = retryWarnings.Count == 0;
                retryResult.IsLowConfidence = retryWarnings.Count > 0;
                return retryResult;
            }

            // Retry didn't improve — return original with low confidence flag
            result.Warnings = warnings;
            result.IsValid = false;
            result.IsLowConfidence = true;
            return result;
        }

        result.IsValid = true;
        result.IsLowConfidence = false;
        return result;
    }

    private async Task<(ScannedReceiptResult Result, int? TokensUsed)> CallOpenAIAsync(List<byte[]> imageBytesList, bool isRetry, CancellationToken cancellationToken)
    {
        var prompt = isRetry ? BuildStrictPrompt() : BuildPrompt();

        var contentParts = new List<object>
        {
            new { type = "text", text = prompt }
        };

        foreach (var imageBytes in imageBytesList)
        {
            var base64 = Convert.ToBase64String(imageBytes);
            contentParts.Add(new
            {
                type = "image_url",
                image_url = new
                {
                    url = $"data:image/jpeg;base64,{base64}",
                    detail = _settings.Detail
                }
            });
        }

        var requestBody = new
        {
            model = _settings.Model,
            messages = new[]
            {
                new { role = "system", content = (object)"You are a precise receipt data extraction assistant. Extract structured data from receipt images. Return ONLY valid JSON." },
                new { role = "user", content = (object)contentParts }
            },
            max_tokens = 2000,
            temperature = 0.0
        };

        var json = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        });

        var client = _httpClientFactory.CreateClient("OpenAI");
        client.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);

        var request = new HttpRequestMessage(HttpMethod.Post, OpenAIEndpoint)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);

        // Retry with exponential backoff
        HttpResponseMessage? response = null;
        for (var attempt = 0; attempt <= _settings.MaxRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                response = await client.SendAsync(request.Clone(), cancellationToken);

                if (response.IsSuccessStatusCode)
                    break;

                var statusCode = (int)response.StatusCode;

                // Rate limit or server error — retry
                if (statusCode is 429 or >= 500)
                {
                    var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                    _logger.LogWarning("OpenAI returned {StatusCode}, retrying in {Delay}s (attempt {Attempt}/{MaxRetries})", statusCode, delay.TotalSeconds, attempt + 1, _settings.MaxRetries);
                    await Task.Delay(delay, cancellationToken);
                    continue;
                }

                // Client error — don't retry
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("OpenAI API error {StatusCode}: {Body}", null, statusCode, errorBody);
                throw new DomainException(
                    userMessage: "Receipt scanning failed. Please try again later.",
                    logMessage: $"OpenAI API returned {statusCode}: {errorBody}",
                    errorCode: ErrorCodes.ReceiptScanFailed,
                    statusCode: StatusCodes.ServiceUnavailable);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                if (attempt == _settings.MaxRetries)
                    throw new TimeoutException("OpenAI API request timed out after all retries");

                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                _logger.LogWarning("OpenAI request timed out, retrying in {Delay}s", delay.TotalSeconds);
                await Task.Delay(delay, cancellationToken);
            }
        }

        if (response == null || !response.IsSuccessStatusCode)
            throw new DomainException(
                userMessage: "Receipt scanning is temporarily unavailable. Please try again later.",
                logMessage: "OpenAI API failed after all retries",
                errorCode: ErrorCodes.ReceiptScanFailed,
                statusCode: StatusCodes.ServiceUnavailable);

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseResponse(responseJson);
    }

    private static (ScannedReceiptResult Result, int? TokensUsed) ParseResponse(string responseJson)
    {
        using var doc = JsonDocument.Parse(responseJson);
        var root = doc.RootElement;

        int? tokensUsed = null;
        if (root.TryGetProperty("usage", out var usage) && usage.TryGetProperty("total_tokens", out var totalTokens))
            tokensUsed = totalTokens.GetInt32();

        var content = root.GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString() ?? string.Empty;

        // Strip markdown code fence if present
        content = content.Trim();
        if (content.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
            content = content[7..];
        else if (content.StartsWith("```"))
            content = content[3..];
        if (content.EndsWith("```"))
            content = content[..^3];
        content = content.Trim();

        var result = JsonSerializer.Deserialize<ScannedReceiptResult>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new ScannedReceiptResult();

        return (result, tokensUsed);
    }

    private static string BuildPrompt()
    {
        return """
            Extract all data from this receipt image with maximum precision and return as JSON with exactly these fields:
            {
              "category": "string or null - business category (e.g. Office Supplies, Meals, Transport, Utilities)",
              "description": "string or null - brief description of the transaction",
              "subtotalAmount": number or null - subtotal before tax/VAT,
              "vatAmount": number or null - tax/VAT amount (may appear as TAX on the receipt),
              "totalAmount": number or null - final total amount paid,
              "currency": "string or null - 3-letter currency code (e.g. NGN, USD, GBP)",
              "transactionDate": "string or null - date in ISO 8601 format (yyyy-MM-dd)",
              "sourceOfIncome": null,
              "paymentMethod": "string or null - one of: DebitCard, CreditCard, BankTransfer, Cash, POS, Other - infer from receipt if possible",
              "vendor": "string or null - merchant or vendor name from the receipt",
              "items": [{"itemName": "string", "amount": number}] or null - list of line items,
              "numberOfItems": number or null - total number of items or null if not available
            }

            Rules:
            - Distinguish between subtotal and total. The total includes tax/VAT.
            - VAT may appear as TAX, GST, or similar on the receipt.
            - Category MUST be inferred based on the merchant name, item names, or receipt context.
              Examples: Supermarket → Groceries | Restaurant → Meals | Fuel station → Transport | Office-related items → Office Supplies
            - If category cannot be reasonably inferred, return "Other" instead of null.
            - paymentMethod: look for payment type on the receipt (e.g. CARD, VISA, CASH, POS, Transfer). Map to the closest enum value.
              If card type is unclear, return "DebitCard". If not found, return null.
            - vendor: extract the merchant/store/business name printed at the top of the receipt.
            - If a field cannot be determined from the receipt, return null except for category. 
            - Do NOT hallucinate numeric values.
            - For items, extract individual line items with their amounts.
            - Return ONLY the JSON object, no explanation.
            """;
    }

    private static string BuildStrictPrompt()
    {
        return """
            IMPORTANT: Extract data from this receipt with maximum precision. This is a RETRY because the first extraction had validation issues.

            Return JSON with exactly these fields:
            {
              "category": "string or null",
              "description": "string or null",
              "subtotalAmount": number or null,
              "vatAmount": number or null,
              "totalAmount": number or null - THIS MUST be the final amount paid and MUST be > 0,
              "currency": "string or null - MUST be exactly 3 letters",
              "transactionDate": "string or null - MUST be a valid date in yyyy-MM-dd format, not in the future",
              "sourceOfIncome": null,
              "paymentMethod": "string or null - one of: DebitCard, CreditCard, BankTransfer, Cash, POS, Other",
              "vendor": "string or null - merchant or business name from the receipt",
              "items": [{"itemName": "string", "amount": number}] or null,
              "numberOfItems": number or null - total number of items or null if not available
            }

            STRICT RULES:
            - totalAmount MUST be greater than 0. If you cannot read it, set to null.
            - If subtotalAmount and vatAmount are both present: subtotalAmount + vatAmount must equal totalAmount.
            - VAT/TAX must NOT exceed totalAmount.
            - Date must be a real date, not in the future.
            - Currency must be a valid 3-letter ISO code.
            - paymentMethod MUST be one of the allowed values or null. Do NOT invent other values.
            - If ANYTHING is uncertain, return null for that field. Do NOT guess.
            - Return ONLY the JSON object.
            """;
    }
}

internal static class HttpRequestMessageExtensions
{
    /// <summary>
    /// Clones an HttpRequestMessage since it cannot be reused after sending.
    /// </summary>
    internal static HttpRequestMessage Clone(this HttpRequestMessage request)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri);

        if (request.Content != null)
        {
            var contentBytes = request.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            clone.Content = new ByteArrayContent(contentBytes);

            foreach (var header in request.Content.Headers)
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        foreach (var header in request.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);

        return clone;
    }
}
