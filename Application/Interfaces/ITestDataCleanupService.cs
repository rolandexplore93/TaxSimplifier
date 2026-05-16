namespace Application.Interfaces;

public interface ITestDataCleanupService
{
    /// <summary>
    /// Hard-deletes a user and every record linked to them across all tables.
    /// Intended for test/dev use only.
    /// </summary>
    /// <param name="email">Email address of the user to purge.</param>
    /// <returns>Summary message, or null if the user was not found.</returns>
    Task<string?> PurgeUserByEmailAsync(string email);
}
