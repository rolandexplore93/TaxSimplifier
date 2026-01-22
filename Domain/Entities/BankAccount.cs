namespace Domain.Entities;

public class BankAccount : BaseEntity<Guid>
{
    public Guid UserId { get; set; }
    public string AccountNumber { get; set; }
    public string AccountName { get; set; }
    public string BankName { get; set; }
    public string? BankCode { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public virtual User? User { get; set; }
    public virtual ICollection<ReferralWithdrawal> ReferralWithdrawals { get; set; } = new List<ReferralWithdrawal>();
}
