using System;
using System.IO;
using Xunit;
using SkyCD.Plugin.Metadata.Volume.Models;
using SkyCD.Plugin.Metadata.Volume.Sources;

namespace SkyCD.Plugin.Metadata.Volume.Tests;

public sealed class UnixVolumeSerialApiTests
{
    [Theory]
    [InlineData("c85a9c217a47f411", "C85A9C21-7A47F411")]
    [InlineData("0", "00000000-00000000")]
    [InlineData("1", "00000000-00000001")]
    public void LinuxFilesystemId_ParsesAsStableDisplayValue(string output, string expected)
    {
        Assert.True(UnixVolumeSerialApi.TryParseLinuxFilesystemId(output, out var identity));
        Assert.Equal(expected, identity);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-hex")]
    [InlineData("10000000000000000")]
    public void LinuxFilesystemId_RejectsMalformedOutput(string? output)
    {
        Assert.False(UnixVolumeSerialApi.TryParseLinuxFilesystemId(output, out var identity));
        Assert.Equal(string.Empty, identity);
    }

    [Fact]
    public void MacVolumeUuid_ParsesCanonicalUppercaseIdentity()
    {
        const string plist = """
            <?xml version="1.0" encoding="UTF-8"?>
            <plist version="1.0">
              <dict>
                <key>DeviceIdentifier</key><string>disk3s1s1</string>
                <key>VolumeUUID</key><string>3f2c1a98-1234-4abc-9def-0123456789ab</string>
              </dict>
            </plist>
            """;

        Assert.True(UnixVolumeSerialApi.TryParseMacVolumeUuid(plist, out var identity));
        Assert.Equal("3F2C1A98-1234-4ABC-9DEF-0123456789AB", identity);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not a plist")]
    [InlineData("<plist version=\"1.0\"><dict></dict></plist>")]
    [InlineData("<plist version=\"1.0\"><dict><key>VolumeUUID</key><string>not-a-uuid</string></dict></plist>")]
    [InlineData("<plist version=\"1.0\"><dict><key>VolumeUUID</key><string>00000000-0000-0000-0000-000000000000</string></dict></plist>")]
    public void MacVolumeUuid_RejectsMissingOrInvalidIdentity(string? plist)
    {
        Assert.False(UnixVolumeSerialApi.TryParseMacVolumeUuid(plist, out var identity));
        Assert.Equal(string.Empty, identity);
    }

    [Fact]
    public void TryGetVolumeIdentity_CurrentUnixVolume_ReportsStableFilesystemId()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        var api = new UnixVolumeSerialApi();
        var root = Path.GetPathRoot(Path.GetTempPath())!;

        Assert.True(api.IsSupported);
        Assert.True(api.TryGetVolumeIdentity(root, out var identity));
        Assert.Equal(VolumeSerialSchema.VolumeFilesystemId, identity.Key);
        Assert.Matches("^[0-9A-F]{8}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{4}-[0-9A-F]{12}$|^[0-9A-F]{8}-[0-9A-F]{8}$", identity.Value);
        Assert.True(api.TryGetVolumeIdentity(root, out var again));
        Assert.Equal(identity, again);
    }

    [Fact]
    public void TryGetVolumeIdentity_OrdinaryDirectory_IsNotAMountRoot()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) return;
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            Assert.False(new UnixVolumeSerialApi().TryGetVolumeIdentity(directory.FullName, out _));
        }
        finally
        {
            directory.Delete();
        }
    }

    [Fact]
    public void TryGetVolumeIdentity_MissingOrBlankRoot_ReturnsNoValue()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return;
        }

        var api = new UnixVolumeSerialApi();
        var missing = Path.Combine(Path.GetTempPath(), "missing-volume-" + Guid.NewGuid().ToString("N"));

        Assert.False(api.TryGetVolumeIdentity(missing, out var identity));
        Assert.Equal(default(VolumeIdentity), identity);
        Assert.False(api.TryGetVolumeIdentity(" ", out identity));
        Assert.Equal(default(VolumeIdentity), identity);
    }
}
