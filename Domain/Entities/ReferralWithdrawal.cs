using Domain.Enums;

namespace Domain.Entities;

public class ReferralWithdrawal : BaseEntity<Guid>
{
    public Guid UserId { get; set; }
    public Guid BankAccountId { get; set; }
    public decimal Amount { get; set; }
    public WithdrawalStatus Status { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? AdminNotes { get; set; }
    public string? ReferenceNumber { get; set; }
    public virtual User? User { get; set; }
    public virtual BankAccount? BankAccount { get; set; }
}
