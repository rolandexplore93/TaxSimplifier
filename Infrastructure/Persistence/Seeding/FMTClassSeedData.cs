using Domain.Enums;

namespace Infrastructure.Persistence.Seeding;

/// <summary>
/// Canonical seed data for FMTClass records.
/// </summary>
public static class FMTClassSeedData
{
    public record SeedEntry(
        TaxReturnsPackageKey PackageKey,
        string ClassName,
        string PlanName,
        string? Description,
        decimal GrossIncomeFrom,
        decimal GrossIncomeTo,
        decimal CostForPayOnce,
        decimal CostForFourInstallment);

    public static IReadOnlyList<SeedEntry> GetAll() =>
    [
        // ── Individual PIT
        new(TaxReturnsPackageKey.ClassA_Individual, "Class A", "Individual - Basic",
            "Personal income tax filing for individuals earning between ₦1 and ₦5M gross annual income.",
            1m, 5_000_000m, 55_000m, 60_000m),

        new(TaxReturnsPackageKey.ClassB_Individual, "Class B", "Individual - Standard",
            "Personal income tax filing for individuals earning between ₦5M and ₦10M gross annual income.",
            5_000_001m, 10_000_000m, 100_000m, 120_000m),

        new(TaxReturnsPackageKey.ClassC_Individual, "Class C", "Individual - Plus",
            "Personal income tax filing for individuals earning between ₦10M and ₦15M gross annual income.",
            10_000_001m, 15_000_000m, 120_000m, 150_000m),

        new(TaxReturnsPackageKey.ClassD_Individual, "Class D", "Individual - Premium",
            "Personal income tax filing for individuals earning between ₦15M and ₦25M gross annual income.",
            15_000_001m, 25_000_000m, 200_000m, 240_000m),

        new(TaxReturnsPackageKey.ClassE_Individual, "Class E", "Individual - Elite",
            "Personal income tax filing for individuals earning above ₦25M gross annual income.",
            25_000_001m, 999_999_999_999.99m, 350_000m, 420_000m),

        // ── Business PIT
        new(TaxReturnsPackageKey.ClassA_Business, "Class A", "Business - Basic",
            "Business income tax filing for businesses earning between ₦1 and ₦5M gross annual income.",
            1m, 5_000_000m, 100_000m, 120_000m),

        new(TaxReturnsPackageKey.ClassB_Business, "Class B", "Business - Standard",
            "Business income tax filing for businesses earning between ₦5M and ₦10M gross annual income.",
            5_000_001m, 10_000_000m, 125_000m, 150_000m),

        new(TaxReturnsPackageKey.ClassC_Business, "Class C", "Business - Plus",
            "Business income tax filing for businesses earning between ₦10M and ₦15M gross annual income.",
            10_000_001m, 15_000_000m, 160_000m, 192_000m),

        new(TaxReturnsPackageKey.ClassD_Business, "Class D", "Business - Premium",
            "Business income tax filing for businesses earning between ₦15M and ₦25M gross annual income.",
            15_000_001m, 25_000_000m, 350_000m, 360_000m),

        new(TaxReturnsPackageKey.ClassE_Business, "Class E", "Business - Elite",
            "Business income tax filing for businesses earning above ₦25M gross annual income.",
            25_000_001m, 999_999_999_999.99m, 500_000m, 600_000m),

        // ── Small Company CIT (pricing TBD)
        // new(TaxReturnsPackageKey.ClassA_SmallCompany, "Class A", "Small Company - Basic",
        //     "Corporate income tax filing for small companies earning between ₦1M and ₦5M gross annual income.",
        //     1_000_000m, 5_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassB_SmallCompany, "Class B", "Small Company - Standard",
        //     "Corporate income tax filing for small companies earning between ₦5M and ₦10M gross annual income.",
        //     5_000_001m, 10_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassC_SmallCompany, "Class C", "Small Company - Plus",
        //     "Corporate income tax filing for small companies earning between ₦10M and ₦25M gross annual income.",
        //     10_000_001m, 25_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassD_SmallCompany, "Class D", "Small Company - Premium",
        //     "Corporate income tax filing for small companies earning between ₦25M and ₦50M gross annual income.",
        //     25_000_001m, 50_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassE_SmallCompany, "Class E", "Small Company - Elite",
        //     "Corporate income tax filing for small companies earning above ₦50M gross annual income.",
        //     50_000_001m, decimal.MaxValue, 0m, 0m),

        // ── Medium Company CIT (pricing TBD)
        // new(TaxReturnsPackageKey.ClassA_MediumCompany, "Class A", "Medium Company - Basic",
        //     "Corporate income tax filing for medium companies earning between ₦25M and ₦50M gross annual income.",
        //     25_000_000m, 50_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassB_MediumCompany, "Class B", "Medium Company - Standard",
        //     "Corporate income tax filing for medium companies earning between ₦50M and ₦100M gross annual income.",
        //     50_000_001m, 100_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassC_MediumCompany, "Class C", "Medium Company - Plus",
        //     "Corporate income tax filing for medium companies earning between ₦100M and ₦250M gross annual income.",
        //     100_000_001m, 250_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassD_MediumCompany, "Class D", "Medium Company - Premium",
        //     "Corporate income tax filing for medium companies earning between ₦250M and ₦500M gross annual income.",
        //     250_000_001m, 500_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassE_MediumCompany, "Class E", "Medium Company - Elite",
        //     "Corporate income tax filing for medium companies earning above ₦500M gross annual income.",
        //     500_000_001m, decimal.MaxValue, 0m, 0m),

        // ── Large Company CIT (pricing TBD)
        // new(TaxReturnsPackageKey.ClassA_LargeCompany, "Class A", "Large Company - Basic",
        //     "Corporate income tax filing for large companies earning between ₦100M and ₦500M gross annual income.",
        //     100_000_000m, 500_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassB_LargeCompany, "Class B", "Large Company - Standard",
        //     "Corporate income tax filing for large companies earning between ₦500M and ₦1B gross annual income.",
        //     500_000_001m, 1_000_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassC_LargeCompany, "Class C", "Large Company - Plus",
        //     "Corporate income tax filing for large companies earning between ₦1B and ₦5B gross annual income.",
        //     1_000_000_001m, 5_000_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassD_LargeCompany, "Class D", "Large Company - Premium",
        //     "Corporate income tax filing for large companies earning between ₦5B and ₦50B gross annual income.",
        //     5_000_000_001m, 50_000_000_000m, 0m, 0m),
        //
        // new(TaxReturnsPackageKey.ClassE_LargeCompany, "Class E", "Large Company - Elite",
        //     "Corporate income tax filing for large companies earning above ₦50B gross annual income.",
        //     50_000_000_001m, decimal.MaxValue, 0m, 0m),
    ];
}
