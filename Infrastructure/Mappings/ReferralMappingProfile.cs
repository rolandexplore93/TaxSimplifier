// REFACTORING NOTE: This file is COMMENTED OUT
// AutoMapper mappings for Referral entities are no longer needed
// We now use Domain entities directly in the database (no separate *DB models)
// See: Infrastructure/Repositories/ReferralCodeRepository.cs (2-param pattern)
// See: Infrastructure/Repositories/ReferralRewardTierRepository.cs (2-param pattern)
// See: Infrastructure/Repositories/ReferralTrackingRepository.cs (2-param pattern)
// See: Infrastructure/Repositories/ReferralTransactionRepository.cs (2-param pattern)
// See: Infrastructure/Repositories/ReferralAccountRepository.cs (2-param pattern)
// You can delete this file after confirming everything works

/*
using AutoMapper;
using Domain.Entities;
using Infrastructure.Persistence.Models;

namespace Infrastructure.Mappings;

public class ReferralMappingProfile : Profile
{
    public ReferralMappingProfile()
    {
     // Referral Code mappings
        CreateMap<ReferralCode, ReferralCodeDB>().ReverseMap();

      // Referral Reward Tier mappings
    CreateMap<ReferralRewardTier, ReferralRewardTierDB>().ReverseMap();

        // Referral Tracking mappings
     CreateMap<ReferralTracking, ReferralTrackingDB>().ReverseMap();

        // Referral Transaction mappings
   CreateMap<ReferralTransaction, ReferralTransactionDB>().ReverseMap();

        // Referral Account mappings
        CreateMap<ReferralAccount, ReferralAccountDB>().ReverseMap();
    }
}
*/
