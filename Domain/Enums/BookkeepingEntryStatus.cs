namespace Domain.Enums;

public enum BookkeepingEntryStatus
{
    /// <summary>User is still editing — default for all new entries</summary>
    Draft = 1,

    /// <summary>User has submitted the entry for expert review</summary>
    Submitted = 2,

    /// <summary>Tax expert is actively reviewing the entry</summary>
    InReview = 3,

    /// <summary>Tax expert has reconciled the entry</summary>
    Reconciled = 4
}
