using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Extensions;

public static class IdentityResultExtensions
{
    public static string? GetErrorsAsString(this IdentityResult result)
    {
        var errors = result.Errors.FirstOrDefault(result => true)?.Description;
        return errors;
    }
}
