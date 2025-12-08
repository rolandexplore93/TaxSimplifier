using Application.Common.Mappings;
using Domain.Entities;

namespace Presentation.DTO.Waitlists;

public class WaitlistResponse : IMapFrom<Waitlist>
{
    public int Id { get; set; }
    public string Email { get; set; }
    public string? IPAddress { get; set; }
    public DateTime CreatedOn { get; set; }
}
