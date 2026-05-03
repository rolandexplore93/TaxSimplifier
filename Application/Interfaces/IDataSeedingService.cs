namespace Application.Interfaces;

public interface IDataSeedingService
{
    Task<bool> SeedAdminRoleAndUserAsync();
    Task SeedFMTClassDataAsync();
    Task SeedSystemParametersAsync();
    Task<bool> HasBeenSeededAsync(string seedName);
    Task RecordSeedingAsync(string seedName, bool success, string? errorMessage = null);
}
