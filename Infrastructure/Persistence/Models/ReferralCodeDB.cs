//using Application.Common.Mappings;
//using Domain.Common;
//using Domain.Entities;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace Infrastructure.Persistence.Models;

//[Table("ReferralCodes")]
//public class ReferralCodeDB : IDatabaseModel<Guid>, IMapFrom<ReferralCode>
//{
//    public Guid Id { get; set; }
//    public Guid UserId { get; set; }
//    public string Code { get; set; }
//    public DateTime CreatedAt { get; set; }
//    public DateTime? ExpiresAt { get; set; }
//    public int UsageCount { get; set; }
//    public int? MaxUsageCount { get; set; }
//    public bool IsActive { get; set; }

//    // Navigation properties
//    public virtual ApplicationIdentityUser User { get; set; }
//    public virtual ICollection<ReferralTrackingDB> Trackings { get; set; } = new List<ReferralTrackingDB>();
//}
