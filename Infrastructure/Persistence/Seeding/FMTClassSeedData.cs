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

        new(TaxReturnsPackageKey.ClassC_Individual, "Class C", "Individual - Premium",
            "Personal income tax filing for individuals earning between ₦10M and ₦15M gross annual income.",
            10_000_001m, 15_000_000m, 120_000m, 150_000m),

        new(TaxReturnsPackageKey.ClassD_Individual, "Class D", "Individual - Executive",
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

        new(TaxReturnsPackageKey.ClassC_Business, "Class C", "Business - Premium",
            "Business income tax filing for businesses earning between ₦10M and ₦15M gross annual income.",
            10_000_001m, 15_000_000m, 160_000m, 192_000m),

        new(TaxReturnsPackageKey.ClassD_Business, "Class D", "Business - Executive",
            "Business income tax filing for businesses earning between ₦15M and ₦25M gross annual income.",
            15_000_001m, 25_000_000m, 350_000m, 360_000m),

        new(TaxReturnsPackageKey.ClassE_Business, "Class E", "Business - Elite",
            "Business income tax filing for businesses earning above ₦25M gross annual income.",
            25_000_001m, 999_999_999_999.99m, 500_000m, 600_000m),


        // -- CIT - LLC
         new(TaxReturnsPackageKey.ClassA_LLC, "Class A", "LLC (Small Company) - Basic",
             "Corporate income tax filing for LLCs earning between N1 and N10M gross annual turnover.",
             1m, 10_000_000m, 150_000m, 180_000m),

         new(TaxReturnsPackageKey.ClassB_LLC, "Class B", "LLC (Small Company) - Standard",
             "Corporate income tax filing for LLCs earning between N10M and N50M gross annual turnover.",
             10_000_001m, 50_000_000m, 200_000m, 240_000m),

         new(TaxReturnsPackageKey.ClassC_LLC, "Class C", "LLC (Small Company) - Premium",
             "Corporate income tax filing for LLCs earning between N50M and N100M gross annual turnover.",
             50_000_001m, 100_000_000m, 250_000m, 300_000m),

         new(TaxReturnsPackageKey.ClassD_LLC, "Class D", "LLC (Medium Company) - Executive",
             "Corporate income tax filing for LLCs earning between N100M and N250M gross annual turnover.",
             100_000_001m, 250_000_000m, 400_000m, 480_000m),

         new(TaxReturnsPackageKey.ClassE_LLC, "Class E", "LLC (Large Company) - Elite",
             "Corporate income tax filing for LLCs earning above N250M gross annual turnover.",
             250_000_001m, 999_999_999_999.99m, 600_000m, 720_000m),

        // -- CIT - PLC
         new(TaxReturnsPackageKey.ClassA_PLC, "Class A", "PLC - Basic",
             "Corporate income tax filing for PLCs earning between N1 and N100M gross annual income.",
             1m, 100_000_000m, 250_000m, 300_000m),

         new(TaxReturnsPackageKey.ClassB_PLC, "Class B", "PLC - Standard",
             "Corporate income tax filing for PLCs earning between N100M and N250M gross annual income.",
             100_000_001m, 250_000_000m, 400_000m, 480_000m),

         new(TaxReturnsPackageKey.ClassC_PLC, "Class C", "PLC - Premium",
             "Corporate income tax filing for PLCs earning between N250M and N500M gross annual income.",
             250_000_001m, 500_000_000m, 500_000m, 600_000m),

         new(TaxReturnsPackageKey.ClassD_PLC, "Class D", "PLC - Executive",
             "Corporate income tax filing for PLCs earning between N500M and N1B gross annual income.",
             500_000_001m, 1_000_000_000m, 600_000m, 720_000m),

         new(TaxReturnsPackageKey.ClassE_PLC, "Class E", "PLC - Elite",
             "Corporate income tax filing for PLCs earning above N1B gross annual income.",
             1_000_000_001m, 9_999_999_999_999.99m, 1_000_000m, 1_200_000m),


        // -- NGO - Limited by Guarantee
         new(TaxReturnsPackageKey.ClassA_NGO_GTE, "Class A", "NGO GTE - Basic",
             "Tax filing for NGOs limited by guarantee earning between N1 and N10M gross annual income.",
             1m, 10_000_000m, 55_000m, 60_000m),

         new(TaxReturnsPackageKey.ClassB_NGO_GTE, "Class B", "NGO GTE - Standard",
             "Tax filing for NGOs limited by guarantee earning between N10M and N25M gross annual income.",
             10_000_001m, 25_000_000m, 100_000m, 120_000m),

         new(TaxReturnsPackageKey.ClassC_NGO_GTE, "Class C", "NGO GTE - Premium",
             "Tax filing for NGOs limited by guarantee earning between N25M and N100M gross annual income.",
             25_000_001m, 100_000_000m, 200_000m, 240_000m),

         new(TaxReturnsPackageKey.ClassD_NGO_GTE, "Class D", "NGO GTE - Executive",
             "Tax filing for NGOs limited by guarantee earning between N100M and N500M gross annual income.",
             100_000_001m, 500_000_000m, 300_000m, 360_000m),

         new(TaxReturnsPackageKey.ClassE_NGO_GTE, "Class E", "NGO GTE - Elite",
             "Tax filing for NGOs limited by guarantee earning above N500M gross annual income.",
             500_000_001m, 999_999_999_999.99m, 500_000m, 600_000m),

        // -- NGO - Incorporated Trustees
         new(TaxReturnsPackageKey.ClassA_NGO_IT, "Class A", "NGO IT - Basic",
             "Tax filing for NGOs with incorporated trustees earning between N1 and N10M gross annual income.",
             1m, 10_000_000m, 55_000m, 60_000m),

         new(TaxReturnsPackageKey.ClassB_NGO_IT, "Class B", "NGO IT - Standard",
             "Tax filing for NGOs with incorporated trustees earning between N10M and N25M gross annual income.",
             10_000_001m, 25_000_000m, 100_000m, 120_000m),

         new(TaxReturnsPackageKey.ClassC_NGO_IT, "Class C", "NGO IT - Premium",
             "Tax filing for NGOs with incorporated trustees earning between N25M and N100M gross annual income.",
             25_000_001m, 100_000_000m, 200_000m, 240_000m),

         new(TaxReturnsPackageKey.ClassD_NGO_IT, "Class D", "NGO IT - Executive",
             "Tax filing for NGOs with incorporated trustees earning between N100M and N500M gross annual income.",
             100_000_001m, 500_000_000m, 300_000m, 360_000m),

         new(TaxReturnsPackageKey.ClassE_NGO_IT, "Class E", "NGO IT - Elite",
             "Tax filing for NGOs with incorporated trustees earning above N500M gross annual income.",
             500_000_001m, 999_999_999_999.99m, 500_000m, 600_000m),
    ];
}
