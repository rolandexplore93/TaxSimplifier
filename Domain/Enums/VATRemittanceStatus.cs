namespace Domain.Enums;

public enum VATRemittanceStatus
{
    NotStarted = 0,   // Not started yet
    Processing = 1,   // User already paid us to file their VAT
    FiledByUser = 2,  // User handled externally
    FiledByFMT = 3,   // We handled it
    Overdue = 4,       // Past deadline
    ProcessingOverdue = 5 // User paid after they missed deadline, we are trying to file on their behalf
}
