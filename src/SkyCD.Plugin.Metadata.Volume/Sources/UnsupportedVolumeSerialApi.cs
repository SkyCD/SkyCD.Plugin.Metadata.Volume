namespace SkyCD.Plugin.Metadata.Volume.Sources;

/// <summary>Platform stub for systems that expose no volume serial API.</summary>
internal sealed class UnsupportedVolumeSerialApi : IVolumeSerialApi
{
    public static UnsupportedVolumeSerialApi Instance { get; } = new();

    private UnsupportedVolumeSerialApi()
    {
    }

    public bool IsSupported => false;

    public bool TryGetVolumeIdentity(string rootPath, out VolumeIdentity identity)
    {
        identity = default;
        return false;
    }
}
