namespace Domain.Enums;

public enum TaxFilingStatus
{
    BookkeepingOngoing,
    IncomeExpenseReconciliation,
    FinancialStatementPreparation,
    TaxFilingInprogress,
    InvoiceSentToTaxPayer,
    InvoicePaidByTaxPayer,
    AwaitingTaxClearance,
    TaxFilingCompleted
}
