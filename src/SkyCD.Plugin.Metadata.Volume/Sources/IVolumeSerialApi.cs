namespace SkyCD.Plugin.Metadata.Volume.Sources;

/// <summary>A stable schema key and value reported by the platform volume identity seam.</summary>
internal readonly record struct VolumeIdentity(string Key, string Value);

/// <summary>Read-only OS volume identity seam; exists so tests can fake every platform outcome.</summary>
internal interface IVolumeSerialApi
{
    /// <summary>False when the current platform cannot query volume identities.</summary>
    bool IsSupported { get; }

    /// <summary>
    /// True and fills <paramref name="identity"/> on a genuine report — including a genuinely
    /// reported zero; false on any API failure or when the volume exposes no identity.
    /// </summary>
    bool TryGetVolumeIdentity(string rootPath, out VolumeIdentity identity);
}
