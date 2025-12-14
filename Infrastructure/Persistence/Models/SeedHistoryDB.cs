using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Infrastructure.Persistence.Models;

public class SeedHistoryDB : IDatabaseModel<int>
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }
    public string SeedName { get; set; }
    public DateTime SeededAt { get; set; }
    public string SeededBy { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
