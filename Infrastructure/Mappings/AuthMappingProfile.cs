//using Application.Commands.Auth;
//using AutoMapper;
//using Domain.Entities;
//using Infrastructure.Persistence.Models;

//namespace Infrastructure.Mappings;

//public class AuthMappingProfile : Profile
//{
//    public AuthMappingProfile()
//    {
//        // REFACTORING NOTE: RefreshToken mapping removed
//        // RefreshToken entity is now used directly in the database (no separate RefreshTokenDB model)
//        // See: Domain/Entities/RefreshToken.cs
//        // See: Infrastructure/Persistence/Configurations/RefreshTokenConfiguration.cs
    
//        // No mappings needed for Auth module anymore
//        // (All Request DTOs have been eliminated in Phase 1)
//    }
//}
