using Application.Commands.Waitlists;
using Application.Common.Mappings;
using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Waitlists;

public class CreateWaitlistRequest : IMapFrom<CreateWaitlistCommand>
{
    [Required] public string Email { get; set; }
}
