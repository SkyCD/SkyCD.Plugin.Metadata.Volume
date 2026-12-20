using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Volume.Sources;

namespace SkyCD.Plugin.Metadata.Volume;

/// <summary>
/// Captures the filesystem volume serial of a mounted volume or a data disc while the host captures media
/// info. An audio CD exposes no filesystem, so its capture returns nothing. Absence is reported by returning
/// no capture, so a genuinely reported zero serial is never stored as a failure and a failure never fabricates
/// a placeholder. The plugin degrades to a no-op on unsupported platforms.
/// </summary>
public sealed class VolumeSerialPlugin : IMetadataGatherer
{
    public string SourceId => "SkyCD.Plugin.VolumeSerial";
    public string DisplayName => "Volume Serial";

    public bool IsSupported(MetadataGatheringInput input) =>
        input.FileName is null && input.IndexSource is null &&
        input.Path is { Length: > 0 } path && Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.IsFile;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private readonly IVolumeSerialApi api;

    public VolumeSerialPlugin()
        : this(CreateDefaultApi())
    {
    }

    internal VolumeSerialPlugin(IVolumeSerialApi api)
    {
        this.api = api;
    }

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target, IDictionary<string, object> properties,
        MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!api.IsSupported || !IsSupported(input) ||
            string.IsNullOrWhiteSpace(input.Path) ||
            !api.TryGetVolumeIdentity(input.Path, out var identity))
            return Task.FromResult(MetadataGatheringResult.Skip(SourceId));

        cancellationToken.ThrowIfCancellationRequested();
        properties[identity.Key] = identity.Value;
        return Task.FromResult(MetadataGatheringResult.Success(SourceId));
    }

    private static IVolumeSerialApi CreateDefaultApi()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsVolumeSerialApi();
        }

        if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            return new UnixVolumeSerialApi();
        }

        return UnsupportedVolumeSerialApi.Instance;
    }
}
