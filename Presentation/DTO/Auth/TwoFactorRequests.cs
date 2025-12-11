using System.ComponentModel.DataAnnotations;

namespace Presentation.DTO.Auth;

public class Enable2FARequest
{
    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Code { get; set; }
}

public class Enable2FAResponse
{
    public string Secret { get; set; }
    public string QrCodeUri { get; set; }
    public byte[] QrCodeImage { get; set; }
    public string Message { get; set; }
}

public class Verify2FARequest
{
    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Code { get; set; }
}

public class Disable2FARequest
{
    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Code { get; set; }
}
