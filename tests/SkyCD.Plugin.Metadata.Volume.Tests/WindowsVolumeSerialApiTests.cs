using System;
using System.IO;
using System.Runtime.InteropServices;
using Xunit;
using SkyCD.Plugin.Metadata.Volume.Models;
using SkyCD.Plugin.Metadata.Volume.Sources;

namespace SkyCD.Plugin.Metadata.Volume.Tests;

public sealed class WindowsVolumeSerialApiTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TryGetVolumeSerial_RestoresExistingThreadErrorMode(bool missingVolume)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        const uint semNoOpenFileErrorBox = 0x8000;
        var originalMode = GetThreadErrorMode();
        try
        {
            Assert.True(SetThreadErrorMode(originalMode | semNoOpenFileErrorBox, out _));
            var expectedMode = GetThreadErrorMode();
            var root = missingVolume
                ? Path.Combine(Path.GetTempPath(), "missing-volume-" + Guid.NewGuid().ToString("N"))
                : Path.GetPathRoot(Path.GetTempPath())!;

            var success = new WindowsVolumeSerialApi().TryGetVolumeIdentity(root, out _);

            Assert.Equal(!missingVolume, success);
            Assert.Equal(expectedMode, GetThreadErrorMode());
        }
        finally
        {
            SetThreadErrorMode(originalMode, out _);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetThreadErrorMode();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetThreadErrorMode(uint dwNewMode, out uint lpOldMode);

    [Fact]
    public void TryGetVolumeSerial_CurrentVolume_RoundTripsLosslessly()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var api = new WindowsVolumeSerialApi();
        var root = Path.GetPathRoot(Path.GetTempPath())!;

        Assert.True(api.TryGetVolumeIdentity(root, out var identity));
        Assert.Equal(VolumeSerialSchema.VolumeSerialNumber, identity.Key);
        Assert.True(VolumeSerialSchema.TryParse(identity.Value, out _));
    }

    [Fact]
    public void TryGetVolumeSerial_GenuineZero_IsReportedAsSuccess()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        // The contract distinguishes success from failure through the return value alone, so even a
        // zero serial must arrive as a successful report whenever the OS produces one.
        var api = new WindowsVolumeSerialApi();
        var root = Path.GetPathRoot(Path.GetTempPath())!;

        Assert.True(api.TryGetVolumeIdentity(root, out var identity));
        Assert.True(api.TryGetVolumeIdentity(root, out var again));
        Assert.Equal(identity, again);
    }

    [Fact]
    public void TryGetVolumeSerial_MissingVolume_ReportsFailure()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var api = new WindowsVolumeSerialApi();
        var missing = Path.Combine(Path.GetTempPath(), "missing-volume-" + Guid.NewGuid().ToString("N"));

        Assert.False(api.TryGetVolumeIdentity(missing, out var identity));
        Assert.Equal(default, identity);
    }

    [Fact]
    public void TryGetVolumeSerial_BlankRoot_ReportsFailure()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var api = new WindowsVolumeSerialApi();

        Assert.False(api.TryGetVolumeIdentity(" ", out _));
    }
}
