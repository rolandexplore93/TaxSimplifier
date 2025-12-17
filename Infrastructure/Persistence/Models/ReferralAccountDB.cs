//using Application.Common.Mappings;
//using Domain.Common;
//using Domain.Entities;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace Infrastructure.Persistence.Models;

//[Table("ReferralAccounts")]
//public class ReferralAccountDB : IDatabaseModel<Guid>, IMapFrom<ReferralAccount>
//{
//    public Guid Id { get; set; }
//    public Guid UserId { get; set; }
//    public decimal PendingBalance { get; set; }
//    public decimal AvailableBalance { get; set; }
//    public decimal TotalEarned { get; set; }
//    public decimal TotalWithdrawn { get; set; }
//    public int TotalReferrals { get; set; }
//    public int ActiveReferrals { get; set; }
//    public DateTime? LastCreditedAt { get; set; }
//    public DateTime? LastWithdrawalAt { get; set; }
//    public DateTime CreatedAt { get; set; }
//    public DateTime? UpdatedAt { get; set; }

//    // Navigation property
//    public virtual ApplicationIdentityUser User { get; set; }
//}
