namespace Domain.Enums;

public enum PaymentForService
{
    TaxReturnsFullPayment = 101,
    TaxReturnsPlanUpgrade = 102,
    TaxReturnsInstallment1 = 103,
    TaxReturnsInstallment2 = 104,
    TaxReturnsInstallment3 = 105,
    TaxReturnsInstallment4 = 106,
    TaxReturnsComplete = 107,
    TaxProfileActivation = 108, // Tax profile activation paid by a TPN
    TINRegistration = 201,
    CACRegistration = 301,
    NINRegistration = 401,
    TaxConsultation = 501,
    Trademarking = 601,
    Refund_TaxReturns = 701,
    Refund_TIN = 702,
    Refund_CAC = 703,
    Refund_NIN = 704,
    Refund_TaxConsultation = 705,
    Withdrawal_Referrer = 801,

    // VAT Remittance — Single Month (900 series)
    VATRemittanceSingleJanuary = 901,
    VATRemittanceSingleFebruary = 902,
    VATRemittanceSingleMarch = 903,
    VATRemittanceSingleApril = 904,
    VATRemittanceSingleMay = 905,
    VATRemittanceSingleJune = 906,
    VATRemittanceSingleJuly = 907,
    VATRemittanceSingleAugust = 908,
    VATRemittanceSingleSeptember = 909,
    VATRemittanceSingleOctober = 910,
    VATRemittanceSingleNovember = 911,
    VATRemittanceSingleDecember = 912,
    // VAT Remittance — Bundle (current/future consecutive months)
    VATRemittanceBundle = 913,
    // VAT Remittance — Overdue month(s)
    VATRemittanceOverdue = 914
}
