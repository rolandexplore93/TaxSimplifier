using Application.Common.Mappings;
using Domain.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Infrastructure.Persistence.Models;

[Table("Waitlists")]
public class WaitlistDB : IDatabaseModel<int>, IMapFrom<Waitlist>
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    public string Email { get; set; }
    public string? IPAddress { get; set; }
    public DateTime CreatedOn { get; set; }
}
