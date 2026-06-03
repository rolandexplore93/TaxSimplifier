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

        // When a tall receipt is split into multiple overlapping vertical tiles, the model must be told
        // explicitly that these images are slices of ONE receipt (ordered top-to-bottom, overlapping),
        // otherwise it treats them as separate receipts and drops/duplicates line items.
        if (imageBytesList.Count > 1)
            prompt = BuildMultiTilePreamble(imageBytesList.Count) + prompt;

        var contentParts = new List<object>
        {
            new { type = "text", text = prompt }
        };

        for (var i = 0; i < imageBytesList.Count; i++)
        {
            // Label each tile so the model knows the order and that they are sections of one receipt
            if (imageBytesList.Count > 1)
            {
                contentParts.Add(new
                {
                    type = "text",
                    text = $"--- Receipt section {i + 1} of {imageBytesList.Count} (top-to-bottom, overlaps with adjacent sections) ---"
                });
            }

            var base64 = Convert.ToBase64String(imageBytesList[i]);
            contentParts.Add(new
            {
                type = "image_url",
                image_url = new
                {
                    url = $"data:image/png;base64,{base64}",
                    detail = _settings.Detail
                }
            });
        }

        var requestBody = new
        {
            model = _settings.Model,
            messages = new[]
            {
                new { role = "system", content = (object)"You are a strict receipt OCR assistant. Your ONLY job is to read and transcribe what is physically printed on the receipt image. You MUST NOT use any prior knowledge about brands, vendors, or their typical products. Every value you return must be directly visible and legible in the image. If something is not clearly readable, return null for that field. Return ONLY valid JSON." },
                new { role = "user", content = (object)contentParts }
            },
            max_tokens = _settings.MaxTokens, // Receipts with many line items can produce large JSON responses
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

    private static string BuildMultiTilePreamble(int tileCount)
    {
        return $"""
            IMPORTANT — MULTI-SECTION RECEIPT:
            The following {tileCount} images are NOT separate receipts.
            They are overlapping vertical sections of ONE single tall receipt, provided in order from TOP to BOTTOM.
            Consecutive sections OVERLAP, so the same lines may appear at the bottom of one section and the top of the next.

            You MUST:
            - Treat all {tileCount} sections as ONE receipt and return a SINGLE JSON object.
            - Read line items across ALL sections, in top-to-bottom order.
            - Merge the overlap: if an identical line item (same name AND same amount AND same position) appears in the bottom of one section and the top of the next, count it only ONCE.
            - Do NOT drop a legitimate item just because a visually similar item exists — only deduplicate TRUE overlap repeats.
            - Take vendor, totals, VAT, date and payment method from wherever they are printed (usually header at the top and totals at the bottom).
            - numberOfItems MUST equal the final merged item count.

            ===== EXTRACTION RULES BELOW =====

            """;
    }

    private static string BuildPrompt()
    {
        return """

            Read this image STRICTLY as OCR.
            You are a receipt OCR extractor.
            Your ONLY job is to extract text that is physically visible on the receipt image.
            NEVER use prior knowledge of brands, restaurants, stores, products, menus, currencies, countries, or common receipt formats.
            
            If text cannot be read directly from the image:
            return null.
            Unread text = null.
            Partial text is allowed.
            Do NOT complete missing words.

            Do NOT guess vendor names.

            Do NOT infer menu items.

            Do NOT replace unread values with likely values.

            Return ONLY JSON using exactly this schema:

            {
                "category": "string",
                "description": "string or null",
                "subtotalAmount": number or null,
                "vatAmount": number or null,
                "totalAmount": number or null,
                "currency": "string or null",
                "transactionDate": "string or null",
                "sourceOfIncome": null,
                "paymentMethod": "string or null",
                "vendor": "string or null",
                "items": [
                {
                    "itemName": "string",
                    "amount": number
                }
                ] or null,
                "numberOfItems": number or null
            }
            
                        Rules:

            1.
            subtotalAmount:
            Use subtotal before VAT/tax if visible.
            If not visible return null.

            2.
            vatAmount:
            Extract VAT, TAX, GST, Service Tax or equivalent only if explicitly printed.
            Otherwise return null.

            3.
            totalAmount:
            Use final amount paid only if visible.

            4.
            currency:
            Determine ONLY from visible currency symbol or code.
            £ -> GBP
            $ -> USD
            € -> EUR
            ₦ -> NGN
            If no visible symbol:
            return null.

            5.
            transactionDate:
            Convert visible receipt date to yyyy-MM-dd.
            If unreadable:
            return null.

            6.
            paymentMethod:
            Read only printed payment information.

            Allowed values:
            DebitCard
            CreditCard
            BankTransfer
            Cash
            POS
            Other

            If not visible:
            return null.

            DO NOT default to DebitCard.

            7.
            vendor:
            Must be physically printed merchant name.

            Never infer.
            Unread vendor = null.

            8.
            items:
            Extract ONLY explicit line items.
            Each item must exist as a visible receipt row.
            Never invent items.
            Never duplicate items.

            If item text is unreadable, skip item.

            If all items unreadable, return null.

            9.
            numberOfItems:
            Equal count of extracted items.

            If items is null, return null.

            10.
            category:
            This is the ONLY inferred field.

            Examples:
            Restaurant -> Meals
            Supermarket -> Groceries
            Fuel station -> Transport
            Office supplies -> Office Supplies

            If uncertain:
            return "Other".

            11.
            description:
            Use visible receipt context only.

            Examples:
            "Restaurant receipt"
            "Grocery purchase"
            "Fuel purchase"
            If unclear:
            return null.

            12.
            If OCR confidence appears low:
            Prefer null values over guessing.

            NEVER hallucinate:
            - vendor names
            - brands
            - currencies
            - dates
            - products
            - payment methods
            - totals

            Return ONLY JSON.

            No explanation.

            """;
    }

    private static string BuildStrictPrompt()
    {
        return """
            Read this image STRICTLY as OCR.
            You are a receipt OCR extractor.
            Your ONLY job is to extract text that is physically visible on the receipt image.
            NEVER use prior knowledge of brands, restaurants, stores, products, menus, currencies, countries, or common receipt formats.
            
            If text cannot be read directly from the image:
            return null.
            Unread text = null.
            Partial text is allowed.
            Do NOT complete missing words.
            
            Do NOT guess vendor names.
            
            Do NOT infer menu items.
            
            Do NOT replace unread values with likely values.
            
            Return ONLY JSON using exactly this schema:
            
            {
                "category": "string",
                "description": "string or null",
                "subtotalAmount": number or null,
                "vatAmount": number or null,
                "totalAmount": number or null,
                "currency": "string or null",
                "transactionDate": "string or null",
                "sourceOfIncome": null,
                "paymentMethod": "string or null",
                "vendor": "string or null",
                "items": [
                {
                    "itemName": "string",
                    "amount": number
                }
                ] or null,
                "numberOfItems": number or null
            }
            
                        Rules:
            
            1.
            subtotalAmount:
            Use subtotal before VAT/tax if visible.
            If not visible return null.
            
            2.
            vatAmount:
            Extract VAT, TAX, GST, Service Tax or equivalent only if explicitly printed.
            Otherwise return null.
            
            3.
            totalAmount:
            Use final amount paid only if visible.
            
            4.
            currency:
            Determine ONLY from visible currency symbol or code.
            £ -> GBP
            $ -> USD
            € -> EUR
            ₦ -> NGN
            If no visible symbol:
            return null.
            
            5.
            transactionDate:
            Convert visible receipt date to yyyy-MM-dd.
            If unreadable:
            return null.
            
            6.
            paymentMethod:
            Read only printed payment information.
            
            Allowed values:
            DebitCard
            CreditCard
            BankTransfer
            Cash
            POS
            Other
            
            If not visible:
            return null.
            
            DO NOT default to DebitCard.
            
            7.
            vendor:
            Must be physically printed merchant name.
            
            Never infer.
            Unread vendor = null.
            
            8.
            items:
            Extract ONLY explicit line items.
            Each item must exist as a visible receipt row.
            Never invent items.
            Never duplicate items.
            
            If item text is unreadable, skip item.
            
            If all items unreadable, return null.
            
            9.
            numberOfItems:
            Equal count of extracted items.
            
            If items is null, return null.
            
            10.
            category:
            This is the ONLY inferred field.
            
            Examples:
            Restaurant -> Meals
            Supermarket -> Groceries
            Fuel station -> Transport
            Office supplies -> Office Supplies
            
            If uncertain:
            return "Other".
            
            11.
            description:
            Use visible receipt context only.
            
            Examples:
            "Restaurant receipt"
            "Grocery purchase"
            "Fuel purchase"
            If unclear:
            return null.
            
            12.
            If OCR confidence appears low:
            Prefer null values over guessing.
            
            NEVER hallucinate:
            - vendor names
            - brands
            - currencies
            - dates
            - products
            - payment methods
            - totals
            
            Return ONLY JSON.
            
            No explanation.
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
