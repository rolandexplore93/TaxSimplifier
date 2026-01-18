using Domain.Enums;

namespace Application.Settings;

public class FreeTrialFeatureConfiguration
{
    public static readonly List<FreeTrialFeature> Features = new()
    {
        new FreeTrialFeature
        {
            FeatureKey = FeatureKey.BookkeepingUpload,
            IsEnabled = true,
            UsageLimit = 10,
            Description = "Upload up to 10 documents (5 income + 5 expenses)"
        },
       new FreeTrialFeature
       {
            FeatureKey = FeatureKey.BankStatementUpload,
            IsEnabled = false,
            UsageLimit = null,
            Description = "Bank statement upload is not allowed in free trial"
       },
       new FreeTrialFeature
        {
            FeatureKey = FeatureKey.ExportFinancialReport,
            IsEnabled = false,
            UsageLimit = null,
            Description = "Export financial report is not allowed in free trial"
        },
    };

    public static readonly List<FeatureKey> DisabledFeatures = new()
    {
        //FeatureKey.TaxFilingAdvanced,
        //FeatureKey.TaxConsultation,
        //FeatureKey.PrioritySupport,
        //FeatureKey.TaxPlanning,
        //FeatureKey.MultipleFilings,
        //FeatureKey.AuditSupport
    };
}

public class FreeTrialFeature
{
    public FeatureKey FeatureKey { get; set; }
    public bool IsEnabled { get; set; }
    public int? UsageLimit { get; set; }
    public string Description { get; set; }
}
