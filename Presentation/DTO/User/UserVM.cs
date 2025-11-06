using Application.Common.Mappings;
using System.Text.Json.Serialization;

namespace Presentation.DTO.User;

public class UserVM : IMapFrom<Domain.Entities.User>
{
    public string Id { get; init; }
    public string UserName { get; init; }
    public string Email { get; init; }
    [JsonIgnore]
    public string? PasswordHash { get; init; }
}
