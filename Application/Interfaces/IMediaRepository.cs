using Domain.Entities;

namespace Application.Interfaces;

public interface IMediaRepository : IRepositoryCrud<Media, Guid>
{
    Task<IEnumerable<Media>> GetByBookkeepingIdAsync(Guid bookkeepingId);
    Task<Media?> GetByCloudinaryPublicIdAsync(string publicId);
    Task<IEnumerable<Media>> GetActiveFilesByBookkeepingIdAsync(Guid bookkeepingId);
}
