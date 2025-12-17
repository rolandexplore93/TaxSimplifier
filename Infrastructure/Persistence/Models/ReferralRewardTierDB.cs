// REFACTORING NOTE: This file is COMMENTED OUT
// This DB model is no longer needed - we now use ReferralRewardTier entity directly
// See: Domain/Entities/ReferralRewardTier.cs
// See: Infrastructure/Persistence/Configurations/ReferralRewardTierConfiguration.cs
// See: Infrastructure/Repositories/ReferralRewardTierRepository.cs
// You can delete this file after confirming everything works

/*
using Application.Common.Mappings;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace Infrastructure.Persistence.Models;

[Table("ReferralRewardTiers")]
public class ReferralRewardTierDB : IDatabaseModel<Guid>, IMapFrom<ReferralRewardTier>
{
  public Guid Id { get; set; }
    public ServiceType ServiceType { get; set; }
    public decimal RewardAmount { get; set; }
 public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
  public string? Description { get; set; }
}
*/
