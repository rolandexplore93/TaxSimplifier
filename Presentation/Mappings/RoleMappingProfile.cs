using Application.Commands.Roles;
using AutoMapper;
using Presentation.DTO.Roles;

namespace Presentation.Mappings;

public class RoleMappingProfile : Profile
{
    public RoleMappingProfile()
    {
        CreateMap<CreateRoleRequest, CreateRoleCommand>();
        CreateMap<UpdateRoleRequest, UpdateRoleCommand>();
    }
}
