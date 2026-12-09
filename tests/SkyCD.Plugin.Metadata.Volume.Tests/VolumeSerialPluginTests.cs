using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using Xunit;
using SkyCD.Plugin.Metadata.Volume.Models;
using SkyCD.Plugin.Metadata.Volume.Sources;

namespace SkyCD.Plugin.Metadata.Volume.Tests;

public sealed class VolumeSerialPluginTests
{
    private static readonly MediaTarget Volume = new(MediaTargetKind.Volume, "E:\\", "E:\\");

    private sealed class FakeVolumeSerialApi(bool isSupported, bool succeeds, uint serial) : IVolumeSerialApi
    {
        public bool IsSupported => isSupported;
        public string? RequestedRootPath { get; private set; }

        public bool TryGetVolumeSerial(string rootPath, out uint volumeSerial)
        {
            RequestedRootPath = rootPath;
            volumeSerial = succeeds ? serial : 0;
            return succeeds;
        }
    }

    private static async Task<(MetadataGatheringResult Result, Dictionary<string, object> Properties)> GatherAsync(
        VolumeSerialPlugin plugin, MediaTarget? root, CancellationToken cancellationToken = default)
    {
        using var input = new MetadataGatheringInput { MediaRoot = root };
        var properties = new Dictionary<string, object>();
        var result = await plugin.GatherAsync(MetadataTarget.Text("volume"), properties, input, cancellationToken);
        return (result, properties);
    }

    [Fact]
    public async Task Capture_KnownSerial_StoresLosslessDisplayForm()
    {
        var api = new FakeVolumeSerialApi(true, true, 0x1234ABCDu);
        var plugin = new VolumeSerialPlugin(api);

        var (result, properties) = await GatherAsync(plugin, Volume);
        Assert.True(result.Succeeded);
        var value = Assert.Single(properties);

        Assert.Equal(VolumeSerialSchema.VolumeSerialNumber, value.Key);
        Assert.Equal("1234-ABCD", Assert.IsType<string>(value.Value));
        Assert.Equal("E:\\", api.RequestedRootPath);
    }

    [Fact]
    public async Task Capture_ZeroSerial_ReportsGenuineZeroInsteadOfFailure()
    {
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(true, true, 0u));

        var (result, properties) = await GatherAsync(plugin, Volume);

        Assert.True(result.Succeeded);
        Assert.Equal("0000-0000", Assert.Single(properties).Value);
    }

    [Fact]
    public async Task Capture_MaxSerial_IsLossless()
    {
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(true, true, uint.MaxValue));

        var (result, properties) = await GatherAsync(plugin, Volume);
        Assert.True(result.Succeeded);
        var value = Assert.Single(properties);

        Assert.Equal("FFFF-FFFF", Assert.IsType<string>(value.Value));
        Assert.True(VolumeSerialSchema.TryParse(Assert.IsType<string>(value.Value), out var parsed));
        Assert.Equal(uint.MaxValue, parsed);
    }

    [Fact]
    public async Task Capture_ApiFailure_ReturnsNoValueInsteadOfPlaceholder()
    {
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(true, false, 0u));

        var (result, properties) = await GatherAsync(plugin, Volume);
        Assert.True(result.Skipped);
        Assert.Empty(properties);
    }

    [Fact]
    public async Task Capture_UnsupportedPlatform_ReturnsNoValue()
    {
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(false, true, 0x1234ABCDu));

        var (result, properties) = await GatherAsync(plugin, Volume);
        Assert.True(result.Skipped);
        Assert.Empty(properties);
    }

    [Fact]
    public void Supports_VolumesAndOpticalDiscs()
    {
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(true, true, 1u));

        Assert.True(plugin.Supports(Volume));
        Assert.True(plugin.Supports(Volume with { Kind = MediaTargetKind.OpticalDisc }));
        Assert.False(plugin.Supports(Volume with { Kind = MediaTargetKind.Folder }));
    }

    [Fact]
    public async Task Capture_WithoutLocation_ReturnsNoValue()
    {
        var api = new FakeVolumeSerialApi(true, true, 0x1234ABCDu);
        var plugin = new VolumeSerialPlugin(api);

        var (result, properties) = await GatherAsync(plugin, Volume with { Location = null });
        Assert.True(result.Skipped);
        Assert.Empty(properties);
        Assert.Null(api.RequestedRootPath);
    }

    [Fact]
    public async Task Capture_Cancelled_Throws()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(true, true, 1u));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            GatherAsync(plugin, Volume, cancellation.Token));
    }

    [Fact]
    public async Task Gather_MissingMediaRoot_Skips()
    {
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(true, true, 1u));

        var (result, properties) = await GatherAsync(plugin, null);
        Assert.True(result.Skipped);
        Assert.Empty(properties);
    }

    [Fact]
    public async Task Capture_PublishesStableSchema()
    {
        var plugin = new VolumeSerialPlugin(new FakeVolumeSerialApi(true, true, 0x1234ABCDu));

        var (result, _) = await GatherAsync(plugin, Volume);
        var capture = Assert.IsType<MediaTargetCapture>(result.TargetCapture);

        Assert.Equal(VolumeSerialSchema.MetadataSchemaId, capture.Schema.Id);
        Assert.Equal(1, capture.Schema.Version);
        var field = Assert.Single(capture.Schema.Fields);
        Assert.Equal(VolumeSerialSchema.VolumeSerialNumber, field.Key);
        Assert.Null(plugin.Descriptor.PrimaryExtension);
    }

    [Theory]
    [InlineData(0u, "0000-0000")]
    [InlineData(0x00010002u, "0001-0002")]
    [InlineData(0x1234ABCDu, "1234-ABCD")]
    [InlineData(uint.MaxValue, "FFFF-FFFF")]
    public void Format_TryParse_RoundTripsLosslessly(uint serial, string expected)
    {
        Assert.Equal(expected, VolumeSerialSchema.Format(serial));
        Assert.True(VolumeSerialSchema.TryParse(expected, out var parsed));
        Assert.Equal(serial, parsed);
    }
}
