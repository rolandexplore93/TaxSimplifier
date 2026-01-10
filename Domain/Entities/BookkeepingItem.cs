namespace Domain.Entities;

public class BookkeepingItem : BaseEntity<Guid>
{
    public Guid BookkeepingId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool? IsDeductible { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedAt { get; set; }
    public virtual Bookkeeping? Bookkeeping { get; set; }
}
