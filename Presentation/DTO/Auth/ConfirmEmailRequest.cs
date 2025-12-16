using Application.Commands.Auth;
using Application.Common.Mappings;
using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Auth;

public class ConfirmEmailRequest : IMapFrom<ConfirmEmailCommand>
{
    [Required]
    public string EncryptedUserId { get; set; }

    [Required]
    public string Token { get; set; }
}
