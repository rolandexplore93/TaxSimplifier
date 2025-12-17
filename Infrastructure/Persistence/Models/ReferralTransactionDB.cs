//using Application.Common.Mappings;
//using Domain.Common;
//using Domain.Entities;
//using Domain.Enums;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace Infrastructure.Persistence.Models;

//[Table("ReferralTransactions")]
//public class ReferralTransactionDB : IDatabaseModel<Guid>, IMapFrom<ReferralTransaction>
//{
//    public Guid Id { get; set; }
//    public Guid ReferralTrackingId { get; set; }
//    public Guid ReferrerId { get; set; }
//    public Guid RefereeId { get; set; }
//    public ReferralTransactionType TransactionType { get; set; }
//    public ServiceType? ServiceType { get; set; }
//    public Guid? SubscriptionId { get; set; }
//    public decimal Amount { get; set; }
//    public ReferralTransactionStatus Status { get; set; }
//    public DateTime CreatedAt { get; set; }
//    public DateTime? CreditedAt { get; set; }
//    public string? Metadata { get; set; }
//    public string? Notes { get; set; }

//    // Navigation properties
//    public virtual ReferralTrackingDB ReferralTracking { get; set; }
//    public virtual ApplicationIdentityUser Referrer { get; set; }
//    public virtual ApplicationIdentityUser Referee { get; set; }
//}
////  REFACTORING NOTE: This file is COMMENTED OUT
//// This DB model is no longer needed - we now use ReferralTransaction entity directly
//// See: Domain/Entities/ReferralTransaction.cs
//// See: Infrastructure/Persistence/Configurations/ReferralTransactionConfiguration.cs
//// See: Infrastructure/Repositories/ReferralTransactionRepository.cs
//// You can delete this file after confirming everything works

///*
//using Application.Common.Mappings;
//using Domain.Common;
//using Domain.Entities;
//using Domain.Enums;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace Infrastructure.Persistence.Models;

//[Table("ReferralTransactions")]
//public class ReferralTransactionDB : IDatabaseModel<Guid>, IMapFrom<ReferralTransaction>
//{
//  public Guid Id { get; set; }
//    public Guid ReferralTrackingId { get; set; }
//    public Guid ReferrerId { get; set; }
//public Guid RefereeId { get; set; }
// public ReferralTransactionType TransactionType { get; set; }
//    public ServiceType? ServiceType { get; set; }
//    public Guid? SubscriptionId { get; set; }
//    public decimal Amount { get; set; }
//  public ReferralTransactionStatus Status { get; set; }
//    public DateTime CreatedAt { get; set; }
//  public DateTime? CreditedAt { get; set; }
//    public string? Metadata { get; set; }
//    public string? Notes { get; set; }

//    // Navigation properties
//    public virtual ReferralTrackingDB ReferralTracking { get; set; }
//    public virtual ApplicationIdentityUser Referrer { get; set; }
//    public virtual ApplicationIdentityUser Referee { get; set; }
//}
//*/
