using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using SkyCD.Plugin.Metadata.Volume.Models;

namespace SkyCD.Plugin.Metadata.Volume.Sources;

/// <summary>
/// Read-only filesystem identity on Linux and macOS. Linux uses coreutils <c>stat -f %i</c> for the
/// filesystem ID; macOS uses <c>diskutil info -plist</c> for the volume UUID. Neither writes, elevates
/// nor reads file contents, and any unsupported mount or process failure reports no identity.
/// </summary>
internal sealed class UnixVolumeSerialApi : IVolumeSerialApi
{
    private const int ProcessTimeoutMilliseconds = 2000;

    public bool IsSupported => OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();

    public bool TryGetVolumeIdentity(string rootPath, out VolumeIdentity identity)
    {
        identity = default;
        if (string.IsNullOrWhiteSpace(rootPath) || !IsMountedRoot(rootPath))
        {
            return false;
        }

        if (OperatingSystem.IsLinux())
        {
            var stat = FirstExisting("/usr/bin/stat", "/bin/stat");
            if (stat is null || !TryRun(stat, ["-f", "-c", "%i", "--", rootPath], out var output) ||
                !TryParseLinuxFilesystemId(output, out var value))
            {
                return false;
            }

            identity = new VolumeIdentity(VolumeSerialSchema.VolumeFilesystemId, value);
            return true;
        }

        if (OperatingSystem.IsMacOS())
        {
            var diskutil = FirstExisting("/usr/sbin/diskutil", "/sbin/diskutil");
            if (diskutil is null || !TryRun(diskutil, ["info", "-plist", rootPath], out var output) ||
                !TryParseMacVolumeUuid(output, out var value))
            {
                return false;
            }

            identity = new VolumeIdentity(VolumeSerialSchema.VolumeFilesystemId, value);
            return true;
        }

        return false;
    }

    private static bool IsMountedRoot(string path)
    {
        if (!Path.IsPathFullyQualified(path)) return false;
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        return DriveInfo.GetDrives().Any(drive => string.Equals(
            Path.TrimEndingDirectorySeparator(drive.RootDirectory.FullName), root, StringComparison.Ordinal));
    }

    internal static bool TryParseLinuxFilesystemId(string? output, out string identity)
    {
        identity = string.Empty;
        var text = output?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 16 ||
            !ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        identity = VolumeSerialSchema.FormatFilesystemId(value);
        return true;
    }

    internal static bool TryParseMacVolumeUuid(string? plist, out string identity)
    {
        identity = string.Empty;
        if (string.IsNullOrWhiteSpace(plist))
        {
            return false;
        }

        try
        {
            var document = XDocument.Parse(plist);
            var key = document.Descendants().FirstOrDefault(element => element.Name.LocalName == "key" &&
                string.Equals(element.Value, "VolumeUUID", StringComparison.Ordinal));
            var value = key?.ElementsAfterSelf().FirstOrDefault(element => element.Name.LocalName == "string")?.Value;
            if (!Guid.TryParse(value, out var uuid) || uuid == Guid.Empty)
            {
                return false;
            }

            identity = VolumeSerialSchema.FormatFilesystemId(uuid);
            return true;
        }
        catch (System.Xml.XmlException)
        {
            return false;
        }
    }

    private static string? FirstExisting(params string[] paths) => paths.FirstOrDefault(File.Exists);

    private static bool TryRun(string fileName, IReadOnlyList<string> arguments, out string output)
    {
        output = string.Empty;
        try
        {
            var start = new ProcessStartInfo
            {
                FileName = fileName,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start);
            if (process is null)
            {
                return false;
            }

            var standardOutput = process.StandardOutput.ReadToEndAsync();
            var standardError = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(ProcessTimeoutMilliseconds))
            {
                try
                {
                    process.Kill(true);
                }
                catch (InvalidOperationException)
                {
                }

                return false;
            }

            Task.WaitAll(standardOutput, standardError);
            if (process.ExitCode != 0)
            {
                return false;
            }

            output = standardOutput.Result;
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }
}
