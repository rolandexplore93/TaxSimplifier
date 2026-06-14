using Application.Common.Logging;
using Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Reflection;

namespace Infrastructure.Services.Email;

/// <summary>
/// Service for loading email templates from embedded resources or file system
/// Templates are cached in memory for performance
/// </summary>
public class EmailTemplateService : IEmailTemplateService
{
    private readonly IMemoryCache _cache;
    private readonly ILoggerManager _logger;
    private readonly string _templatesBasePath;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    public EmailTemplateService(IMemoryCache cache, ILoggerManager logger)
    {
        _cache = cache;
        _logger = logger;
        
        // Get the base path for templates
        var assemblyLocation = Assembly.GetExecutingAssembly().Location;
        var assemblyDirectory = Path.GetDirectoryName(assemblyLocation) ?? AppContext.BaseDirectory;
        _templatesBasePath = Path.Combine(assemblyDirectory, "Templates", "Email");
    }

    public async Task<string> LoadTemplateAsync(string templateName)
    {
        var cacheKey = $"EmailTemplate_{templateName}";

        if (_cache.TryGetValue(cacheKey, out string? cachedTemplate) && cachedTemplate != null)
        {
            return cachedTemplate;
        }

        var templatePath = Path.Combine(_templatesBasePath, $"{templateName}.html");

        if (!File.Exists(templatePath))
        {
            _logger.LogError("Email template not found: {TemplatePath}", null, templatePath);
            throw new FileNotFoundException($"Email template '{templateName}' not found at path: {templatePath}");
        }

        var template = await File.ReadAllTextAsync(templatePath);

        _cache.Set(cacheKey, template, CacheDuration);
        _logger.LogInfo("Loaded and cached email template: {TemplateName}", templateName);

        return template;
    }

    public async Task<string> RenderTemplateAsync(string templateName, Dictionary<string, string> replacements)
    {
        replacements ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!replacements.ContainsKey("DisclaimerMessage"))
        {
            replacements["DisclaimerMessage"] = GetDefaultDisclaimerMessage(templateName);
        }

        var template = await LoadTemplateAsync(templateName);

        if (template.Contains("{{CommonFooter}}", StringComparison.Ordinal))
        {
            var commonFooter = await LoadTemplateAsync("CommonFooter");
            template = template.Replace("{{CommonFooter}}", commonFooter, StringComparison.Ordinal);
        }

        if (template.Contains("{{CommonDisclaimer}}", StringComparison.Ordinal))
        {
            var commonDisclaimer = await LoadTemplateAsync("CommonDisclaimer");
            template = template.Replace("{{CommonDisclaimer}}", commonDisclaimer, StringComparison.Ordinal);
        }

        foreach (var replacement in replacements)
        {
            // Support both {{Key}} and ${Key} placeholder formats
            template = template
                .Replace($"{{{{{replacement.Key}}}}}", replacement.Value)
                .Replace($"${{{replacement.Key}}}", replacement.Value);
        }

        return template;
    }

    private static string GetDefaultDisclaimerMessage(string templateName)
    {
        return templateName switch
        {
            "SendTPCInviteEmail" => "You're receiving this email because a Tax Practitioner has created an account for you on FileMyTax.<br>If this wasn't expected, please ignore this message.",
            "PasswordReset" or "PasswordResetConfirmation" => "You're receiving this email because you have a profile on FileMyTax.<br>If this wasn't you, please ignore this message.",
            _ => "You're receiving this email because you recently created an account on FileMyTax.<br>If this wasn't you, please ignore this message."
        };
    }
}
