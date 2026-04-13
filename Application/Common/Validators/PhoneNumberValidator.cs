using FluentValidation;

namespace Application.Common.Validators;

/// <summary>
/// Reusable phone number validation rules for E.164 format.
/// E.164 format: +[country code][subscriber number], e.g., +2347037673423, +14155552671
/// </summary>
public static class PhoneNumberValidator
{
    /// <summary>
    /// E.164 phone number pattern: starts with +, followed by 1-9 digit, then 6-14 more digits (7-15 digits total).
    /// </summary>
    public const string E164Pattern = @"^\+[1-9]\d{6,14}$";

    public const string E164ErrorMessage = "Phone number must be in E.164 format (e.g., +2347037673423, +14155552671)";

    /// <summary>
    /// Adds E.164 phone number validation rules to a required phone number field.
    /// </summary>
    public static IRuleBuilderOptions<T, string> IsValidE164PhoneNumber<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty()
            .WithMessage("Phone number is required")
            .Matches(E164Pattern)
            .WithMessage(E164ErrorMessage);
    }

    /// <summary>
    /// Adds E.164 phone number validation rules to an optional phone number field.
    /// Only validates format when the value is provided.
    /// </summary>
    public static IRuleBuilderOptions<T, string?> IsValidOptionalE164PhoneNumber<T>(this IRuleBuilder<T, string?> ruleBuilder)
    {
        return ruleBuilder
            .Matches(E164Pattern)
            .WithMessage(E164ErrorMessage);
    }
}
