namespace Domain.Enums;

public enum BillingStatus
{
    None = 0,        // Trial or no billing created yet
    OnTrack = 1,     // Payments up to date
    PastDue = 2,     // Payment missed
    Settled = 3      // Fully paid (e.g. annual paid in full)
}
