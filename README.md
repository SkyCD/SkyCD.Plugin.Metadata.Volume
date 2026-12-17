[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.Volume?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.Volume?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Volume/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.Volume/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Volume/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.Volume/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Volume/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Volume Serial Number

When a filesystem is formatted or mounted, it gives the volume an identity: a short value created for that filesystem. Two discs can carry the same name, and the identity is what tells them apart. This plugin reads the identifier from the volume and stores it on the drive or disc entry in your catalog, so you can tell two identically named volumes apart later.

## What this plugin supports

SkyCD reads the identity while it scans a drive or a disc and stores one property on that entry:

- `VolumeSerialNumber` on Windows: eight upper-case hexadecimal digits written as `1A2B-3C4D`, the same form the Windows `vol` command shows. The value comes from the volume itself and the form keeps all 32 bits, so nothing is lost and the text converts back to the original number. It is read with [GetVolumeInformationW](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-getvolumeinformationw).
- `VolumeFilesystemId` on Linux and macOS: the platform filesystem identifier in upper-case hexadecimal form. On Linux it is the 64-bit filesystem ID reported by `stat -f -c %i`, written as two 8-digit groups such as `C85A9C21-7A47F411`. On macOS it is the filesystem volume UUID reported by `diskutil info -plist`, written in canonical form such as `3F2C1A98-1234-4ABC-9DEF-0123456789AB`.

The property appears on the entry's Properties page (Alt+Enter). Every read is read-only, needs no administrator rights and never reads file contents. On Linux and macOS the plugin launches the system `stat` or `diskutil` command with bounded output and a short timeout; an unsupported or unreadable mount reports no value.

### Identity notes

- The Linux filesystem ID is the kernel's filesystem identifier. It is stable while the same filesystem stays mounted, and it is a filesystem identity rather than a hardware serial; it may collide across some network or virtual filesystems, so it is documented here as an identity for duplicate matching rather than a guaranteed globally unique key.
- The macOS volume UUID is the filesystem volume UUID. Some filesystems do not expose one, in which case no value is written.
- Only drives and optical discs receive the property. Folders, files and network locations are skipped.
- A disc with no filesystem, such as an audio CD, produces no value. Neither does a drive that is missing, ejected or unreadable. The plugin never writes a placeholder for a value it could not read.
- A Windows volume that really reports the serial `0000-0000` stores that value, because a zero can be genuine.
- The identifier belongs to the filesystem, not to the hardware. It changes when you reformat the volume, and two different volumes can share one.
- A drive scan only asks for the serial when the **Include Media Info** option is checked. That option is on by default.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Volume Serial Number" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.Volume.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Volume/releases).
2. Rename the extension to `.zip`, extract it, and copy the files under `lib/net10.0` into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**). The package carries the plugin assembly and its dependency manifest; SkyCD supplies the SDK.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.Volume/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK; check out [SkyCD](https://github.com/SkyCD/SkyCD) at `main` under `.host/SkyCD` (or point the MSBuild property `SkyCDHostRoot` at that checkout); restore requires access to the SkyCD GitHub Packages feed.
- The repository has no solution file. Build and test each project:
  - `dotnet build src/SkyCD.Plugin.Metadata.Volume/SkyCD.Plugin.Metadata.Volume.csproj -c Release`
  - `dotnet test tests/SkyCD.Plugin.Metadata.Volume.Tests/SkyCD.Plugin.Metadata.Volume.Tests.csproj -c Release`
- The plugin tests never touch a real disc. They run the plugin against a fake volume query that returns a chosen serial or reports failure, which covers the genuine zero, the largest possible serial, an unsupported platform, a missing drive address and cancellation. The tests that call the Windows query directly return early on other platforms; on Windows they check that the thread error mode is restored and that the serial of the current volume converts back to the number it came from.