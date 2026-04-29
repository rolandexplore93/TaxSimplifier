using Application.Commands.Feedback;
using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace Infrastructure.Services;

public class GoogleSheetService : IGoogleSheetService
{
    private readonly HttpClient _httpClient;
    private readonly GoogleSheetsSettings _settings;
    private readonly ILoggerManager _logger;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GoogleSheetService(HttpClient httpClient, IOptions<GoogleSheetsSettings> settings, ILoggerManager logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<bool> SendFeedbackAsync(SubmitFeedbackCommand payload, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.WebhookUrl))
        {
            _logger.LogWarning("GoogleSheets WebhookUrl is not configured. Feedback submission skipped.");
            return false;
        }

        var json = JsonSerializer.Serialize(payload, SerializerOptions);
        try
        {
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var request = new HttpRequestMessage(HttpMethod.Post, _settings.WebhookUrl) { Content = content };
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            var statusCode = (int)response.StatusCode;

            // Google Apps Script runs doPost on the initial POST and responds with 302 on success
            if (response.IsSuccessStatusCode || statusCode is 301 or 302 or 307 or 308)
            {
                _logger.LogInfo("UserId {UserId}: Feedback submitted to Google Sheets. Status: {StatusCode}", payload.UserId, statusCode);
                return true;
            }
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning("UserId {UserId}: Google Sheets webhook returned unexpected status {StatusCode}. Body: {Body}", payload.UserId, statusCode, body);
            return false;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("UserId {UserId}: Google Sheets feedback request was cancelled.", payload.UserId);
            return false;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError("UserId {UserId}: HTTP error sending feedback to Google Sheets.", ex, payload.UserId);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError("UserId {UserId}: Unexpected error sending feedback to Google Sheets.", ex, payload.UserId);
            return false;
        }
    }
}
