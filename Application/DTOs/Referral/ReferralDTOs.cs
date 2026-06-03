using Domain.Enums;

namespace Application.DTOs.Referral;

/// <summary>
/// Aggregated referral dashboard response
/// </summary>
public class ReferralDashboardDto
{
    public string ReferralCode { get; set; } = string.Empty;
    public string ReferralLink { get; set; } = string.Empty;
    public decimal AvailableBalance { get; set; }
    public decimal PendingBalance { get; set; }
    public decimal TotalEarnings { get; set; }
    public decimal TotalWithdrawn { get; set; }
    public int TotalReferrals { get; set; }
    public int ActiveReferrals { get; set; }
    public int DailyWithdrawalCount { get; set; }
    public bool CanWithdrawToday { get; set; }
    public decimal MinimumWithdrawalAmount { get; set; }
    public IReadOnlyList<BankAccountDto> BankAccounts { get; set; } = new List<BankAccountDto>();
    public IReadOnlyList<ReferralRecordDto> ReferralRecords { get; set; } = new List<ReferralRecordDto>();
}

/// <summary>
/// Record of a referee that this user referred
/// </summary>
public class ReferralRecordDto
{
    public string Name { get; set; } = string.Empty;
    public string BonusType { get; set; } = string.Empty;
    public DateTime DateInitiated { get; set; }
    public string RewardStatus { get; set; } = string.Empty;
    public decimal RewardEarned { get; set; }
}

public class BankAccountDto
{
    public Guid Id { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
}

public class WithdrawalRequestDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public WithdrawalStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? ReferenceNumber { get; set; }
    public BankAccountDto BankAccount { get; set; } = new();
}

public class WithdrawalResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    //public Guid? WithdrawalId { get; set; }
    //public string? ReferenceNumber { get; set; }
    //public decimal? NewAvailableBalance { get; set; }
}

public class WithdrawalHistoryItemDto
{
    public Guid Id { get; set; }
    public string? Reference { get; set; }
    public decimal Amount { get; set; }
    public string Bank { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime DateRequested { get; set; }
    public DateTime? DatePaid { get; set; }
}
