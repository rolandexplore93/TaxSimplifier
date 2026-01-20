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
    Withdrawal_Referrer = 801
}
