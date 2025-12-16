using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class DataSeedingService : IDataSeedingService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationIdentityUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly ILoggerManager _logger;
    private readonly AdminSettings _adminSettings;

    private const string ADMIN_SEED_NAME = "AdminRoleAndUser";

    public DataSeedingService(
        ApplicationDbContext context,
        UserManager<ApplicationIdentityUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        ILoggerManager logger,
        IOptions<AdminSettings> adminSettings)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
        _adminSettings = adminSettings.Value;
    }

    public async Task<bool> SeedAdminRoleAndUserAsync()
    {
        try
        {
            // Check if already seeded
            if (await HasBeenSeededAsync(ADMIN_SEED_NAME))
            {
                _logger.LogInfo("Admin role and user already seeded. Skipping...");
                return true;
            }

            // Check if seeding is enabled
            if (!_adminSettings.EnableSeeding)
            {
                _logger.LogInfo("Admin seeding is disabled in configuration");
                return false;
            }

            _logger.LogInfo("Starting admin role and user seeding...");

            // 1. Create Admin Role
            var adminRoleName = UserRole.Admin.ToString();
            var adminRoleExists = await _roleManager.RoleExistsAsync(adminRoleName);

            if (!adminRoleExists)
            {
                var adminRole = new IdentityRole<Guid>
                {
                    Id = UUID.CreateVersion7(),
                    Name = adminRoleName,
                    NormalizedName = adminRoleName.ToUpperInvariant()
                };

                var roleResult = await _roleManager.CreateAsync(adminRole);
                if (!roleResult.Succeeded)
                {
                    var errorMessage = $"Failed to create Admin role: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}";
                    _logger.LogWarning(errorMessage);
                    await RecordSeedingAsync(ADMIN_SEED_NAME, false, errorMessage);
                    return false;
                }

                _logger.LogInfo("Admin role created successfully");
            }
            else
            {
                _logger.LogInfo("Admin role already exists");
            }

            // 2. Create Admin User
            var adminEmail = _adminSettings.Email;
            var existingAdmin = await _userManager.FindByEmailAsync(adminEmail);

            if (existingAdmin == null)
            {
                var adminUser = new ApplicationIdentityUser
                {
                    Id = UUID.CreateVersion7(),
                    UserName = adminEmail,
                    Email = adminEmail,
                    NormalizedEmail = adminEmail.ToUpperInvariant(),
                    NormalizedUserName = adminEmail.ToUpperInvariant(),
                    FirstName = _adminSettings.FirstName,
                    LastName = _adminSettings.LastName,
                    EmailConfirmed = true,
                    PhoneNumberConfirmed = false,
                    TwoFactorEnabled = false,
                    LockoutEnabled = false,
                    AccessFailedCount = 0,
                    CreatedAt = DateTime.UtcNow
                };

                var userResult = await _userManager.CreateAsync(adminUser, _adminSettings.Password);
                if (!userResult.Succeeded)
                {
                    var errorMessage = $"Failed to create Admin user: {string.Join(", ", userResult.Errors.Select(e => e.Description))}";
                    _logger.LogWarning(errorMessage);
                    await RecordSeedingAsync(ADMIN_SEED_NAME, false, errorMessage);
                    return false;
                }

                // Assign Admin role
                await _userManager.AddToRoleAsync(adminUser, adminRoleName);

                _logger.LogInfo("Admin user created successfully: {Email}", adminEmail);
            }
            else
            {
                _logger.LogInfo("Admin user already exists: {Email}", adminEmail);
            }

            // Record successful seeding
            await RecordSeedingAsync(ADMIN_SEED_NAME, true);

            _logger.LogInfo("Admin role and user seeding completed successfully");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error during admin seeding", ex);
            await RecordSeedingAsync(ADMIN_SEED_NAME, false, ex.Message);
            return false;
        }
    }

    public async Task<bool> HasBeenSeededAsync(string seedName)
    {
        return await _context.Set<SeedHistoryDB>()
            .AnyAsync(s => s.SeedName == seedName && s.Success);
    }

    public async Task RecordSeedingAsync(string seedName, bool success, string? errorMessage = null)
    {
        var seedHistory = new SeedHistoryDB
        {
            SeedName = seedName,
            SeededAt = DateTime.UtcNow,
            SeededBy = "System",
            Success = success,
            ErrorMessage = errorMessage
        };

        _context.Set<SeedHistoryDB>().Add(seedHistory);
        await _context.SaveChangesAsync();
    }
}
