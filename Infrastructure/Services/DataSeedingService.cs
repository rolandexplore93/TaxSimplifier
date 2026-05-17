using Application.Common.Logging;
using Application.Interfaces;
using Application.Settings;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Models;
using Infrastructure.Persistence.Seeding;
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
            if (await HasBeenSeededAsync(ADMIN_SEED_NAME))
            {
                _logger.LogInfo("Admin role and user already seeded. Skipping...");
                return true;
            }

            if (!_adminSettings.EnableSeeding)
            {
                _logger.LogInfo("Admin seeding is disabled in configuration");
                return false;
            }

            _logger.LogInfo("Starting admin role and user seeding...");

            // Create Admin Role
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

            // Create Admin User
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

    public async Task SeedFMTClassDataAsync()
    {
        _logger.LogInfo("Starting FMTClass data seeding (upsert by TaxReturnsPackageKey)...");

        try
        {
            var categoryMap = await EnsureTaxCategoriesAsync();

            var seedEntries = FMTClassSeedData.GetAll();
            var existingClasses = await _context.FMTClasses.ToListAsync();
            var existingByKey = existingClasses.ToDictionary(c => c.TaxReturnsPackageKey);

            int created = 0, updated = 0;

            foreach (var entry in seedEntries)
            {
                var categoryName = DomainUtil.GetTaxCategoryGroup(entry.PackageKey);

                if (!categoryMap.TryGetValue(categoryName, out var category))
                {
                    _logger.LogWarning($"SeedFMTClass: No TaxCategory found for {entry.PackageKey} (mapped to '{categoryName}'). Skipping.");
                    continue;
                }

                if (existingByKey.TryGetValue(entry.PackageKey, out var existing))
                {
                    existing.TaxCategoryId = category.Id;
                    existing.TaxCategoryName = category.CategoryName;
                    existing.TaxCategoryDescription = category.Description;
                    existing.ClassName = entry.ClassName;
                    existing.PlanName = entry.PlanName;
                    existing.Description = entry.Description;
                    existing.GrossIncomeFrom = entry.GrossIncomeFrom;
                    existing.GrossIncomeTo = entry.GrossIncomeTo;
                    existing.CostForPayOnce = entry.CostForPayOnce;
                    existing.CostForFourInstallment = entry.CostForFourInstallment;
                    existing.UpdatedAt = DateTime.UtcNow;
                    existing.LastUpdatedBy = Guid.Empty;
                    updated++;
                }
                else
                {
                    var fmtClass = new FMTClass
                    {
                        Id = UUID.CreateVersion7(),
                        TaxCategoryId = category.Id,
                        TaxCategoryName = category.CategoryName,
                        TaxCategoryDescription = category.Description,
                        ClassName = entry.ClassName,
                        PlanName = entry.PlanName,
                        Description = entry.Description,
                        GrossIncomeFrom = entry.GrossIncomeFrom,
                        GrossIncomeTo = entry.GrossIncomeTo,
                        CostForPayOnce = entry.CostForPayOnce,
                        CostForFourInstallment = entry.CostForFourInstallment,
                        TaxReturnsPackageKey = entry.PackageKey,
                        AddedBy = Guid.Empty,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.FMTClasses.Add(fmtClass);
                    created++;
                }
            }

            await _context.SaveChangesAsync();
            _logger.LogInfo($"FMTClass seeding complete: {created} created, {updated} updated");
        }
        catch (Exception ex)
        {
            _logger.LogError("Error during FMTClass data seeding", ex);
            throw;
        }
    }

    private async Task<Dictionary<string, TaxCategory>> EnsureTaxCategoriesAsync()
    {
        var categoryNames = new[]
        {
            TaxCategoryName.PIT_Individuals,
            TaxCategoryName.PIT_Business,
            TaxCategoryName.CIT_LLC,
            TaxCategoryName.CIT_PLC,
            TaxCategoryName.NGO_GTE,
            TaxCategoryName.NGO_IT
        };

        var existing = await _context.TaxCategories
            .Where(c => categoryNames.Contains(c.CategoryName))
            .ToDictionaryAsync(c => c.CategoryName);

        foreach (var name in categoryNames)
        {
            if (!existing.ContainsKey(name))
            {
                var category = new TaxCategory
                {
                    Id = UUID.CreateVersion7(),
                    CategoryName = name,
                    Description = name,
                    AddedBy = Guid.Empty,
                    CreatedAt = DateTime.UtcNow
                };

                _context.TaxCategories.Add(category);
                existing[name] = category;
            }
        }

        if (_context.ChangeTracker.HasChanges())
        {
            await _context.SaveChangesAsync();
            _logger.LogInfo("TaxCategories ensured for seeding");
        }

        return existing;
    }

    public async Task SeedSystemParametersAsync()
    {
        const string seedName = "Parameters_v1";

        try
        {
            if (await HasBeenSeededAsync(seedName))
            {
                _logger.LogInfo("Parameters already seeded. Skipping...");
                return;
            }

            _logger.LogInfo("Seeding Parameters...");

            var defaults = new[]
            {
                new Parameter(
                    "TaxReturns", "VATRemittance",
                    "VATSinglePricePerMonth",
                    "10000",
                    "Price (NGN) per month for single month VAT remittance filing"),

                new Parameter(
                    "TaxReturns", "VATRemittance",
                    "VATBundlePricePerMonth",
                    "9000",
                    "Price (NGN) per month for bundle month VAT remittance filing"),

                new Parameter(
                    "TaxReturns", "VATRemittance",
                    "VATOverduePricePerMonth",
                    "12000",
                    "Price (NGN) per month for overdue month VAT remittance filing")
            };

            foreach (var param in defaults)
            {
                var exists = await _context.Parameters
                    .AnyAsync(p =>
                        p.Category    == param.Category    &&
                        p.SubCategory == param.SubCategory &&
                        p.Name        == param.Name);

                if (!exists)
                    _context.Parameters.Add(param);
            }

            await _context.SaveChangesAsync();
            await RecordSeedingAsync(seedName, true);
            _logger.LogInfo("Parameters seeding complete");
        }
        catch (Exception ex)
        {
            await RecordSeedingAsync(seedName, false, ex.Message);
            _logger.LogError("Error during Parameters seeding", ex);
            throw;
        }
    }
}
