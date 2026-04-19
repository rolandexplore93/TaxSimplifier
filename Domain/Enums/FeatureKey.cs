namespace Domain.Enums;

public enum FeatureKey
{
    //TaxFilingBasic = 1,
    //TaxFilingAdvanced = 2,
    //MultipleFilings = 3,
    //TaxConsultation = 4,
    //PrioritySupport = 5,
    //TaxPlanning = 6,
    //AuditSupport = 7,
    //IncomeUpload = 8,
    //ExpenseUpload = 9,
    //Extra = 10,
    //VATRecordsDisplay = 13,
    BookkeepingUpload = 11, // Manual + AI shared limit in free trial; unlimited manual for paid
    AIAssistedBookkeepingUpload = 12, // separate AI limit for paid plans (shared with BookkeepingUpload in free trial)
    BankStatementUpload = 13, // allowed 5 uploads in free trial
    ExportFinancialReport = 14 // disallowed in free trial


}
