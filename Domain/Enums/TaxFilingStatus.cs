namespace Domain.Enums;

public enum TaxFilingStatus
{
    NotStarted,
    BookkeepingOngoing,
    IncomeExpenseReconciliation,
    FinancialStatementPreparation,
    TaxFilingInprogress,
    InvoiceSentToTaxPayer,
    InvoicePaidByTaxPayer,
    AwaitingTaxClearance,
    TaxFilingCompleted
}
