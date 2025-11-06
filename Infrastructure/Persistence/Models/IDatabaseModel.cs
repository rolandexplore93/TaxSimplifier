namespace Infrastructure.Persistence.Models;

public interface IDatabaseModel<TKey>
{
    public TKey Id { get; set; }
}
