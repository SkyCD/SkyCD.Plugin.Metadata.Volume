using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.Volume.Models;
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
    public MetadataGatheringScope Scopes => MetadataGatheringScope.Target;
    public string TargetSchemaId => VolumeSerialSchema.MetadataSchemaId;
    public int TargetSchemaVersion => VolumeSerialSchema.MetadataSchemaVersion;
    public IReadOnlyList<string> TargetPropertyKeys => [VolumeSerialSchema.VolumeSerialNumber];

    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.MediaRoot is { } mediaRoot && Supports(mediaRoot);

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

    public bool Supports(MediaTarget target) => target.Kind is MediaTargetKind.Volume or MediaTargetKind.OpticalDisc;

    public Task<MetadataGatheringResult> GatherAsync(MetadataTarget target, IDictionary<string, object> properties,
        MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!api.IsSupported || input.MediaRoot is not { } mediaRoot || !Supports(mediaRoot) ||
            string.IsNullOrWhiteSpace(mediaRoot.Location) || !api.TryGetVolumeSerial(mediaRoot.Location, out var serial))
            return Task.FromResult(MetadataGatheringResult.Skip(SourceId));

        cancellationToken.ThrowIfCancellationRequested();
        properties[VolumeSerialSchema.VolumeSerialNumber] = VolumeSerialSchema.Format(serial);
        return Task.FromResult(MetadataGatheringResult.Success(SourceId));
    }

    private static IVolumeSerialApi CreateDefaultApi()
    {
        if (OperatingSystem.IsWindows())
        {
            return new WindowsVolumeSerialApi();
        }

        return UnsupportedVolumeSerialApi.Instance;
    }
}
