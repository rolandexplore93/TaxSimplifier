using Application.Commands.Waitlists;
using Application.Common.Mappings;
using AutoMapper;
using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Waitlists;

public class CreateBulkWaitlistRequest : IMapFrom<CreateBulkWaitlistCommand>
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one entry is required")]
    [MaxLength(1000, ErrorMessage = "Cannot process more than 1000 entries at once")]
    public List<BulkWaitlistEntry> Entries { get; set; } = new();

    public void Mapping(Profile profile)
    {
        profile.CreateMap<CreateBulkWaitlistRequest, CreateBulkWaitlistCommand>();
        profile.CreateMap<BulkWaitlistEntry, WaitlistEntry>();
    }
}

public class BulkWaitlistEntry
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }
    public string? IPAddress { get; set; }
    public DateTime? CreatedOn { get; set; }
}
