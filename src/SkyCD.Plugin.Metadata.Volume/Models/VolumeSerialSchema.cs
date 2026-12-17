using System;
using System.Globalization;

namespace SkyCD.Plugin.Metadata.Volume.Models;

/// <summary>
/// Stable schema identities and field keys published by the volume serial plugin. The value is the
/// filesystem volume serial number exactly as the OS reports it, displayed in the same lossless
/// upper-case hexadecimal form as the Windows <c>vol</c> command (<c>XXXX-XXXX</c>). It identifies a
/// volume and may change when the volume is reformatted; it is not a hardware manufacturer's serial
/// number and not a cryptographically unique identity.
/// </summary>
public static class VolumeSerialSchema
{

    /// <summary>Filesystem volume serial number: upper-case <c>XXXX-XXXX</c> hexadecimal.</summary>
    public const string VolumeSerialNumber = "VolumeSerialNumber";

    /// <summary>
    /// Cross-platform filesystem identity: on Linux the 64-bit filesystem ID in two upper-case
    /// 8-digit hexadecimal groups, on macOS the filesystem volume UUID in upper-case canonical form.
    /// </summary>
    public const string VolumeFilesystemId = "VolumeFilesystemId";

    /// <summary>Formats the 32-bit Windows serial in the documented, lossless <c>XXXX-XXXX</c> display form.</summary>
    public static string Format(uint volumeSerial) =>
        FormattableString.Invariant($"{(volumeSerial >> 16) & 0xFFFF:X4}-{volumeSerial & 0xFFFF:X4}");

    /// <summary>Formats a 64-bit Linux filesystem ID as two upper-case 8-digit hexadecimal groups.</summary>
    public static string FormatFilesystemId(ulong filesystemId) =>
        FormattableString.Invariant($"{filesystemId >> 32:X8}-{filesystemId & 0xFFFFFFFF:X8}");

    /// <summary>Formats a macOS volume UUID in canonical upper-case form.</summary>
    public static string FormatFilesystemId(Guid volumeUuid) =>
        volumeUuid.ToString("D", CultureInfo.InvariantCulture).ToUpperInvariant();

    /// <summary>Parses a formatted serial back to its 32-bit value, proving <see cref="Format"/> is lossless.</summary>
    public static bool TryParse(string? text, out uint volumeSerial)
    {
        volumeSerial = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var hex = text.Replace("-", string.Empty, StringComparison.Ordinal);
        return hex.Length == 8
            && uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out volumeSerial);
    }
}
