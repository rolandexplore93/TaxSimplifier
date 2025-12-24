using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Identity;

public class TwoFactorTokenProvider<TUser> : DataProtectorTokenProvider<TUser>
    where TUser : class
{
    public TwoFactorTokenProvider(
        IDataProtectionProvider dataProtectionProvider,
        IOptions<TwoFactorTokenProviderOptions> options,
        ILogger<DataProtectorTokenProvider<TUser>> logger)
    : base(dataProtectionProvider, options, logger)
    {
    }
}

public class TwoFactorTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public TwoFactorTokenProviderOptions()
    {
        Name = "TwoFactorTokenProvider";
        TokenLifespan = TimeSpan.FromMinutes(10);
    }
}
