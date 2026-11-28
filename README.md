# Volume Serial Number for SkyCD

Record a filesystem volume serial number when SkyCD catalogs a disk on Windows.

## Install and use

In SkyCD 3, open **Options → Plugins → Browse**, search for **Volume Serial Number**, and install it. Restart SkyCD to load the plugin.

## Platform support

[Windows volume information](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-getvolumeinformationw).

## Run the tests

Run the test suite with the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source.

    dotnet test tests/SkyCD.Plugin.Metadata.Volume.Tests/SkyCD.Plugin.Metadata.Volume.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) accompanies the extracted code.
