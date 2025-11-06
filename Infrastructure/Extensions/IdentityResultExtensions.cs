using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Extensions;

public static class IdentityResultExtensions
{
    public static string? GetErrorsAsString(this IdentityResult result)
    {
        var error = result.Errors.Select(e => e.Description).ToString();
        return error;
    }
}
