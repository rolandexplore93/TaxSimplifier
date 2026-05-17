using Application.Exceptions;
using Domain.Enums;

namespace Application.Settings;

/// <summary>
/// Config-driven plan-to-feature mapping. Defines what features and limits each plan type gets.
/// Free trial features are the same for all users.
/// Paid features are configured per TaxReturnsPackageKey for full per-package granularity.
/// </summary>
public static class PlanFeatureConfiguration
{
    /// <summary>
    /// Free trial features — same for all users regardless of package.
    /// </summary>
    private static readonly List<PlanFeatureTemplate> FreePlanFeatures = new()
    {
        new(FeatureKey.BookkeepingUpload, true, 10,
            "Upload up to 10 bookkeeping records (any combination of income and expenses). Shared limit between Manual and AI-Assisted."),

        new(FeatureKey.AIAssistedBookkeepingUpload, true, 5,
            "AI-Assisted bookkeeping limited to 5 records in free trial (within the overall 10-record bookkeeping limit)."),

        new(FeatureKey.BankStatementUpload, true, 5,
            "Upload up to 5 bank statements in free trial."),

        new(FeatureKey.ExportFinancialReport, false, 0,
            "Export financial report is not available in free trial."),
    };

    /// <summary>
    /// Paid plan features keyed by TaxReturnsPackageKey.
    /// Each package gets its own feature configuration for full flexibility.
    /// </summary>
    private static readonly Dictionary<TaxReturnsPackageKey, List<PlanFeatureTemplate>> PaidPlanFeatures = BuildAllPaidFeatures();

    private static Dictionary<TaxReturnsPackageKey, List<PlanFeatureTemplate>> BuildAllPaidFeatures()
    {
        var features = new Dictionary<TaxReturnsPackageKey, List<PlanFeatureTemplate>>();

        // --- PIT - Individuals (Class A-D) ---
        features[TaxReturnsPackageKey.ClassA_Individual] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassB_Individual] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassC_Individual] = BuildPaidFeatures(aiAssistedLimit: 200);
        features[TaxReturnsPackageKey.ClassD_Individual] = BuildPaidFeatures(aiAssistedLimit: null);
        features[TaxReturnsPackageKey.ClassE_Individual] = BuildPaidFeatures(aiAssistedLimit: null);

        // --- PIT - Businesses (Class A-D) ---
        features[TaxReturnsPackageKey.ClassA_Business] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassB_Business] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassC_Business] = BuildPaidFeatures(aiAssistedLimit: 200);
        features[TaxReturnsPackageKey.ClassD_Business] = BuildPaidFeatures(aiAssistedLimit: null);
        features[TaxReturnsPackageKey.ClassE_Business] = BuildPaidFeatures(aiAssistedLimit: null);

        // --- CIT - LLC (Class A-E) ---
        features[TaxReturnsPackageKey.ClassA_LLC] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassB_LLC] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassC_LLC] = BuildPaidFeatures(aiAssistedLimit: 200);
        features[TaxReturnsPackageKey.ClassD_LLC] = BuildPaidFeatures(aiAssistedLimit: null);
        features[TaxReturnsPackageKey.ClassE_LLC] = BuildPaidFeatures(aiAssistedLimit: null);

        features[TaxReturnsPackageKey.ClassA_PLC] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassB_PLC] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassC_PLC] = BuildPaidFeatures(aiAssistedLimit: 200);
        features[TaxReturnsPackageKey.ClassD_PLC] = BuildPaidFeatures(aiAssistedLimit: null);
        features[TaxReturnsPackageKey.ClassE_PLC] = BuildPaidFeatures(aiAssistedLimit: null);

        features[TaxReturnsPackageKey.ClassA_NGO_GTE] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassB_NGO_GTE] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassC_NGO_GTE] = BuildPaidFeatures(aiAssistedLimit: 200);
        features[TaxReturnsPackageKey.ClassD_NGO_GTE] = BuildPaidFeatures(aiAssistedLimit: null);
        features[TaxReturnsPackageKey.ClassE_NGO_GTE] = BuildPaidFeatures(aiAssistedLimit: null);

        features[TaxReturnsPackageKey.ClassA_NGO_IT] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassB_NGO_IT] = BuildPaidFeatures(aiAssistedLimit: 100);
        features[TaxReturnsPackageKey.ClassC_NGO_IT] = BuildPaidFeatures(aiAssistedLimit: 200);
        features[TaxReturnsPackageKey.ClassD_NGO_IT] = BuildPaidFeatures(aiAssistedLimit: null);
        features[TaxReturnsPackageKey.ClassE_NGO_IT] = BuildPaidFeatures(aiAssistedLimit: null);

        return features;
    }

    private static List<PlanFeatureTemplate> BuildPaidFeatures(int? aiAssistedLimit)
    {
        return new List<PlanFeatureTemplate>
        {
            new(FeatureKey.BookkeepingUpload, true, null,
                "Unlimited manual bookkeeping uploads for paid plans."),

            new(FeatureKey.AIAssistedBookkeepingUpload, true, aiAssistedLimit,
                aiAssistedLimit.HasValue
                    ? $"AI-Assisted bookkeeping upload limit: {aiAssistedLimit}."
                    : "Unlimited AI-Assisted bookkeeping uploads."),

            new(FeatureKey.BankStatementUpload, true, null,
                "Unlimited bank statement uploads for paid plans."),

            new(FeatureKey.ExportFinancialReport, true, null,
                "Export financial report is available for paid plans."),
        };
    }

    /// <summary>
    /// Gets the feature templates for a free plan.
    /// </summary>
    public static List<PlanFeatureTemplate> GetFeaturesForPlan(PlanCategory planCategory)
    {
        if (planCategory == PlanCategory.Free)
            return FreePlanFeatures;

        throw new DomainException(
            userMessage: "No available resources found for the selected plan. Please contact support.",
            logMessage: $"GetFeaturesForPlan(PlanCategory) called with Paid — use the overload with TaxReturnsPackageKey instead.",
            errorCode: ErrorCodes.InvalidOperation,
            statusCode: StatusCodes.BadRequest);
    }

    /// <summary>
    /// Gets the feature templates for a paid plan, resolved by TaxReturnsPackageKey.
    /// </summary>
    public static List<PlanFeatureTemplate> GetFeaturesForPaidPlan(TaxReturnsPackageKey packageKey)
    {
        return PaidPlanFeatures.TryGetValue(packageKey, out var features)
            ? features
            : throw new DomainException(
                userMessage: "No available resources found for the selected plan. Please contact support.",
                logMessage: $"No feature configuration found for TaxReturnsPackageKey: {packageKey}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
    }

    /// <summary>
    /// Maps a PlanType to its PlanCategory (Free or Paid).
    /// </summary>
    public static PlanCategory ToPlanCategory(PlanType planType)
    {
        return planType == PlanType.FreeTrial ? PlanCategory.Free : PlanCategory.Paid;
    }

    /// <summary>
    /// Backward-compatible accessor for free trial features.
    /// </summary>
    public static List<PlanFeatureTemplate> FreeTrialFeatures => FreePlanFeatures;
}

/// <summary>
/// Free = FreeTrial. Paid = PayOnce, TwoInstallments, FourInstallments.
/// </summary>
public enum PlanCategory
{
    Free = 0,
    Paid = 1
}

public class PlanFeatureTemplate
{
    public FeatureKey FeatureKey { get; set; }
    public bool IsEnabled { get; set; }
    public int? UsageLimit { get; set; }
    public string Description { get; set; }

    public PlanFeatureTemplate(FeatureKey featureKey, bool isEnabled, int? usageLimit, string description)
    {
        FeatureKey = featureKey;
        IsEnabled = isEnabled;
        UsageLimit = usageLimit;
        Description = description;
    }
}
