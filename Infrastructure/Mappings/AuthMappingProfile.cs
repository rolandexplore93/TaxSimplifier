using Application.Commands.Auth;
using AutoMapper;
using Domain.Entities;
using Infrastructure.Persistence.Models;

namespace Infrastructure.Mappings;

public class AuthMappingProfile : Profile
{
    public AuthMappingProfile()
    {
        // RefreshToken mappings
        CreateMap<RefreshToken, RefreshTokenDB>().ReverseMap();
    }
}
