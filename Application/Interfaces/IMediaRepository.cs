using Domain.Entities;

namespace Application.Interfaces;

public interface IMediaRepository : IRepositoryCrud<Media, Guid>
{
    Task<IEnumerable<Media>> GetByBookkeepingIdAsync(Guid bookkeepingId);
    Task<Media?> GetByCloudPublicIdAsync(string publicId);
}
