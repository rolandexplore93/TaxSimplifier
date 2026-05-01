namespace Domain.Enums;

public enum VATRemittanceStatus
{
    NotStarted = 0,   // Not started yet
    Processing = 1,   // User already paid us to file their VAT
    FiledByUser = 2,  // User handled externally
    FiledByFMT = 3,   // We handled it
    Overdue = 4       // Past deadline
}
