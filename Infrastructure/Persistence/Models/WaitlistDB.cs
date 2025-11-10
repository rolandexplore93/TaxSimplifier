using System.ComponentModel.DataAnnotations.Schema;

namespace Infrastructure.Persistence.Models
{
    [Table("Waitlists")]
    public class WaitlistDB : IDatabaseModel<int>
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public string Email { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
