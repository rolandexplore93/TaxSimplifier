using Application.Settings;
using Microsoft.Extensions.Options;

namespace Presentation.Helpers;

/// <summary>
/// Validates payment configuration at application startup
/// </summary>
public class PaymentConfigurationValidator
{
    private readonly PaymentSettings _paymentSettings;
    private readonly ILogger<PaymentConfigurationValidator> _logger;
    private readonly IHostEnvironment _environment;

    public PaymentConfigurationValidator(
        IOptions<PaymentSettings> paymentSettings,
        ILogger<PaymentConfigurationValidator> logger,
        IHostEnvironment environment)
    {
        _paymentSettings = paymentSettings.Value;
        _logger = logger;
        _environment = environment;
    }

    public void Validate()
    {
        _logger.LogInformation("Validating payment configuration for environment: {Environment}", _environment.EnvironmentName);

        var errors = new List<string>();

        // Validate VAT Rate
        if (_paymentSettings.VATRate <= 0 || _paymentSettings.VATRate > 100)
        {
            errors.Add($"VATRate must be between 0 and 100. Current value: {_paymentSettings.VATRate}");
        }

        // Validate Callback URL
        if (string.IsNullOrEmpty(_paymentSettings.CallbackUrl))
        {
            errors.Add("CallbackUrl is required");
        }
        else if (!Uri.TryCreate(_paymentSettings.CallbackUrl, UriKind.Absolute, out _))
        {
            errors.Add($"CallbackUrl must be a valid URL. Current value: {_paymentSettings.CallbackUrl}");
        }

        // Validate Default Provider
        if (string.IsNullOrEmpty(_paymentSettings.DefaultProvider))
        {
            errors.Add("DefaultProvider is required");
        }

        // Validate Paystack Configuration (if it's the default provider)
        if (_paymentSettings.DefaultProvider?.Equals("Paystack", StringComparison.OrdinalIgnoreCase) == true)
        {
            ValidatePaystackConfiguration(errors);
        }

        // In Production, enforce strict validation
        if (_environment.IsProduction())
        {
            EnforceProductionSecurityRules(errors);
        }

        if (errors.Any())
        {
            var errorMessage = $"Payment configuration validation failed:\n{string.Join("\n", errors)}";
            _logger.LogError(errorMessage);
            throw new InvalidOperationException(errorMessage);
        }

        _logger.LogInformation("Payment configuration validation successful");
        LogConfigurationSummary();
    }

    private void ValidatePaystackConfiguration(List<string> errors)
    {
        if (string.IsNullOrEmpty(_paymentSettings.Paystack.SecretKey))
        {
            errors.Add("Paystack SecretKey is required when Paystack is the default provider");
        }

        //else if (_environment.IsProduction() 
        //    //&& _paymentSettings.Paystack.SecretKey.StartsWith("sk_test_")
        //)
        //{
        //    errors.Add("WARNING: Using Paystack TEST credentials in PRODUCTION environment!");
        //}

        if (string.IsNullOrEmpty(_paymentSettings.Paystack.PublicKey))
        {
            errors.Add("Paystack PublicKey is required when Paystack is the default provider");
        }

        if (string.IsNullOrEmpty(_paymentSettings.Paystack.BaseUrl))
        {
            errors.Add("Paystack BaseUrl is required");
        }
    }

    private void EnforceProductionSecurityRules(List<string> errors)
    {
        // Ensure no test keys in production
        //if (_paymentSettings.Paystack.SecretKey?.StartsWith("sk_test_") == true)
        //{
        //    errors.Add("CRITICAL: Cannot use Paystack test secret key in production!");
        //}

        //if (_paymentSettings.Paystack.PublicKey?.StartsWith("pk_test_") == true)
        //{
        //    errors.Add("CRITICAL: Cannot use Paystack test public key in production!");
        //}

        // Ensure callback URL is HTTPS in production
        if (!_paymentSettings.CallbackUrl?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true)
        {
            errors.Add("CRITICAL: Callback URL must use HTTPS in production!");
        }
    }

    private void LogConfigurationSummary()
    {
        _logger.LogInformation("Payment Configuration Summary:");
        _logger.LogInformation("- Default Provider: {Provider}", _paymentSettings.DefaultProvider);
        _logger.LogInformation("- VAT Rate: {VATRate}%", _paymentSettings.VATRate);
        _logger.LogInformation("- Callback URL: {CallbackUrl}", _paymentSettings.CallbackUrl);
        _logger.LogInformation("- Paystack Base URL: {BaseUrl}", _paymentSettings.Paystack.BaseUrl);

        // Log masked credentials
        _logger.LogInformation("- Paystack Secret Key: {MaskedKey}", MaskSecret(_paymentSettings.Paystack.SecretKey));
        _logger.LogInformation("- Paystack Public Key: {MaskedKey}", MaskSecret(_paymentSettings.Paystack.PublicKey));

        // Warn about test mode
        if (_paymentSettings.Paystack.SecretKey?.StartsWith("sk_test_") == true)
        {
            _logger.LogWarning("RUNNING IN TEST MODE - Test credentials detected");
        }
    }

    private string MaskSecret(string secret)
    {
        if (string.IsNullOrEmpty(secret))
            return "[NOT SET]";

        if (secret.Length <= 10)
            return "***";

        return $"{secret.Substring(0, 7)}...{secret.Substring(secret.Length - 4)}";
    }
}
