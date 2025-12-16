using FluentValidation;

namespace Domain.Common;

/// <summary>
/// Helper class for generating sequential GUIDs (Version 7 style)
/// Provides better database performance through time-ordered IDs
/// </summary>
public static class UUID
{
    /// <summary>
    /// Creates a new Version 7 (timestamp+random) UUID.
    /// </summary>
    /// <returns>
    /// A <see cref="Guid"/> representing a Version 7 UUID.
    /// </returns>
    /// <remarks>
    /// See: <a href="https://en.wikipedia.org/wiki/Universally_unique_identifier#Version_7_(timestamp_and_random)" />
    /// </remarks>
    public static Guid CreateVersion7() => CreateVersion7(DateTimeOffset.UtcNow);

    /// <summary>
    /// Creates a new Version 7 UUID (Universally Unique Identifier).
    /// </summary>
    /// <returns>
    /// A <see cref="Guid"/> representing a Version 7 UUID.
    /// </returns>
    /// <remarks>
    /// See: <a href="https://en.wikipedia.org/wiki/Universally_unique_identifier#Version_7_(timestamp_and_random)" />
    /// </remarks>
    public static Guid CreateVersion7(DateTimeOffset timestamp)
    {
#if NET9_0_OR_GREATER
        return Guid.CreateVersion7(timestamp);
#else       
        // Get current Unix timestamp in milliseconds
        long ts = timestamp
#if NET45 || NET451 || NET452
            .ToUnixTimeMillisecondsAlternate();
#else
            .ToUnixTimeMilliseconds();
#endif
        if (ts < 0) throw new ArgumentOutOfRangeException(nameof(timestamp)); // Before Unix Epoch

        // We will take the random bytes from base Guid implementation for efficiency
        var guidRandom = Guid.NewGuid();
        var guidRandomBytes = guidRandom.ToByteArray();

        // The timestamp needs to be in the correct byte order for sorting.
        // This algorithm is based on the algorithm used by the .NET 9 Guid.CreateVersion7() method
        // See: https://github.com/dotnet/runtime/blob/main/src/libraries/System.Private.CoreLib/src/System/Guid.cs
        // See: https://en.wikipedia.org/wiki/Universally_unique_identifier
        int a = (int)((ts >> 16) & 0xFFFFFFFF);
        short b = (short)((ts & 0xFFFF));
        var guidTimestamp = new Guid(a, b, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var guidTimestampBytes = guidTimestamp.ToByteArray();

        // Merge timestamp and random bytes into a single byte array
        var guidBytes = new byte[16];
        guidBytes[0] = guidTimestampBytes[0]; // timestamp
        guidBytes[1] = guidTimestampBytes[1]; // timestamp
        guidBytes[2] = guidTimestampBytes[2]; // timestamp
        guidBytes[3] = guidTimestampBytes[3]; // timestamp
        guidBytes[4] = guidTimestampBytes[4]; // timestamp
        guidBytes[5] = guidTimestampBytes[5]; // timestamp
        guidBytes[6] = guidRandomBytes[6]; // random
        guidBytes[7] = (byte)((guidRandomBytes[7] & 0x0F) | 0x70); // version 7
        guidBytes[8] = (byte)((guidRandomBytes[8] & 0x3F) | 0x80); // variant 2
        guidBytes[9] = guidRandomBytes[9]; // random
        guidBytes[10] = guidRandomBytes[10]; // random
        guidBytes[11] = guidRandomBytes[11]; // random
        guidBytes[12] = guidRandomBytes[12]; // random
        guidBytes[13] = guidRandomBytes[13]; // random
        guidBytes[14] = guidRandomBytes[14]; // random
        guidBytes[15] = guidRandomBytes[15]; // random

        // Create and return the GUID
        var guid = new Guid(guidBytes);
        return guid;
#endif
    }

    /// <summary>
    /// Retrieves the version of a UUID.
    /// </summary>
    /// <param name="guid">
    /// The <see cref="Guid"/> instance representing the UUID from which to obtain the version.
    /// </param>
    public static int GetVersion(this Guid guid)
    {
        return guid.ToByteArray()[7] >> 4;
    }

    /// <summary>
    /// Provides validation rules for UUIDs to ensure compliance with specific constraints,
    /// such as verifying the UUID version.
    /// </summary>
    public class ValidatorV7 : AbstractValidator<Guid>
    {
        /// <summary>
        /// Provides validation rules for UUIDs to ensure compliance with specific constraints,
        /// such as verifying the UUID version.
        /// </summary>
        public ValidatorV7()
        {
            RuleFor(x => x)
                .Must(x => UUID.GetVersion(x) == 7)
                .WithMessage("The UUID version must be v7. ({xxxxxxxx-xxxx-7xxx-xxxx-xxxxxxxxxxxx})");
        }
    }
}
