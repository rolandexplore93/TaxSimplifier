namespace Application.Interfaces;

public interface IEmailTemplateService
{
    /// <summary>
    /// Loads an email template and replaces placeholders with provided values
    /// </summary>
    /// <param name="templateName">Name of the template file (without extension)</param>
    /// <param name="replacements">Dictionary of placeholder names and their values</param>
    /// <returns>Rendered HTML content</returns>
    Task<string> RenderTemplateAsync(string templateName, Dictionary<string, string> replacements);

    /// <summary>
    /// Loads a raw email template without any replacements
    /// </summary>
    /// <param name="templateName">Name of the template file (without extension)</param>
    /// <returns>Raw HTML content</returns>
    Task<string> LoadTemplateAsync(string templateName);
}
