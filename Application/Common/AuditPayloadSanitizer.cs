using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Application.Common;

public static class AuditPayloadSanitizer
{
    private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        // Authentication & Security
        "Password",
        "CurrentPassword",
        "NewPassword",
        "ConfirmPassword",
        "OldPassword",
        "PasswordHash",
        "Token",
        "AccessToken",
        "RefreshToken",
        "ResetToken",
        "ConfirmationToken",
        "Secret",
        "SecretKey",
        "ApiKey",
        "ApiSecret",
        "PrivateKey",
        "EncryptedData",
        "SecurityCode",
        "Pin",
        "Otp",
        "TwoFactorCode",
        "VerificationCode",
        
        // User Identity (already captured in separate audit columns)
        "UserId",
        "AdminUserId",
        "IpAddress",
        
        // File streams (not serializable)
        "FileStream",
        
        // Sensitive PII
        "Ssn",
        "SocialSecurityNumber",
        "Nin",
        "TIN",
        "TaxIdentificationNumber",
        "NationalIdentificationNumber",
        "CreditCardNumber",
        "CardNumber",
        "Cvv",
        "AccountNumber"
    };

    private static readonly string[] SensitivePatterns =
    {
        "password",
        "secret",
        "token",
        "credential"
    };

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Sanitizes an object by removing sensitive properties and returns a JSON string
    /// </summary>
    /// <param name="payload">The object to sanitize</param>
    /// <returns>A sanitized JSON string, or null if payload is null</returns>
    public static string? Sanitize(object? payload)
    {
        if (payload == null)
            return null;

        try
        {
            var sanitizedDict = BuildSanitizedDictionary(payload);
            return JsonSerializer.Serialize(sanitizedDict, SerializerOptions);
        }
        catch
        {
            return JsonSerializer.Serialize(new { _sanitizationError = "Failed to sanitize payload" });
        }
    }

    /// <summary>
    /// Sanitizes an object and returns a dictionary (useful for further manipulation)
    /// </summary>
    public static Dictionary<string, object?> BuildSanitizedDictionary(object payload)
    {
        var result = new Dictionary<string, object?>();
        var type = payload.GetType();

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            // Skip properties with [JsonIgnore] attribute
            if (property.GetCustomAttribute<JsonIgnoreAttribute>() != null)
                continue;

            // Skip sensitive property names
            if (IsSensitiveProperty(property.Name))
                continue;

            // Skip non-readable properties
            if (!property.CanRead)
                continue;

            try
            {
                var value = property.GetValue(payload);

                // Skip Stream types (not serializable)
                if (value is Stream)
                    continue;

                // Handle nested objects (but not primitives, strings, or collections)
                if (value != null && ShouldRecurse(value.GetType()))
                {
                    result[property.Name] = BuildSanitizedDictionary(value);
                }
                else
                {
                    result[property.Name] = value;
                }
            }
            catch
            {
                // Skip properties that throw on access
            }
        }

        return result;
    }

    private static bool IsSensitiveProperty(string propertyName)
    {
        if (SensitivePropertyNames.Contains(propertyName))
            return true;

        var lowerName = propertyName.ToLowerInvariant();
        foreach (var pattern in SensitivePatterns)
        {
            if (lowerName.Contains(pattern))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Determines if we should recurse into this type for sanitization
    /// </summary>
    private static bool ShouldRecurse(Type type)
    {
        // Don't recurse into primitives, strings, enums, DateTimes, Guids, or collections
        if (type.IsPrimitive || type.IsEnum)
            return false;

        if (type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime) ||
            type == typeof(DateTimeOffset) || type == typeof(Guid) || type == typeof(TimeSpan))
            return false;

        if (typeof(System.Collections.IEnumerable).IsAssignableFrom(type))
            return false;

        // Recurse into complex objects
        return type.IsClass;
    }
}
