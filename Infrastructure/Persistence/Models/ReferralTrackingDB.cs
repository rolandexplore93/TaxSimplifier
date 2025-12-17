//using Application.Common.Mappings;
//using Domain.Common;
//using Domain.Entities;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace Infrastructure.Persistence.Models;

//[Table("ReferralTrackings")]
//public class ReferralTrackingDB : IDatabaseModel<Guid>, IMapFrom<ReferralTracking>
//{
//    public Guid Id { get; set; }
//    public Guid ReferralCodeId { get; set; }
//    public Guid ReferrerId { get; set; }
//    public Guid RefereeId { get; set; }
//    public string ReferralCode { get; set; }
//    public DateTime? AccountActivatedAt { get; set; }
//    public DateTime? FirstSubscriptionAt { get; set; }
//    public bool ActivationBonusCredited { get; set; }
//    public decimal? ActivationBonusAmount { get; set; }
//    public DateTime? ActivationBonusCreditedAt { get; set; }
//    public decimal TotalBonusEarned { get; set; }
//    public int TotalSubscriptionCount { get; set; }
//    public DateTime CreatedAt { get; set; }
//    public DateTime? UpdatedAt { get; set; }

//    // Navigation properties
//    public virtual ReferralCodeDB ReferralCodeEntity { get; set; }
//    public virtual ApplicationIdentityUser Referrer { get; set; }
//    public virtual ApplicationIdentityUser Referee { get; set; }
//    public virtual ICollection<ReferralTransactionDB> Transactions { get; set; } = new List<ReferralTransactionDB>();
//}
