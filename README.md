# BEYOND THE GATE

A Windows desktop application for IELTS preparation, vocabulary and grammar practice, and visual learning progress.

## Technology
- C# / WPF
- .NET 9
- Windows x64

## Project structure
```
src/
  BEYOND_THE_GATE/       Main desktop application
  BEYOND_THE_GATE.Updater/  Separate update installer
.github/workflows/       Build and release automation
```

## Updating
The application will use GitHub Releases as its update channel.

- The app checks the latest release metadata.
- Release assets contain a self-contained Windows x64 package and a SHA-256 checksum.
- A separate updater installs the package after the main app exits.
- User progress is stored separately under %LOCALAPPDATA% and is not overwritten.
- The updater keeps a rollback copy until the new version starts successfully.

## Development
Requires the .NET 9 SDK and Windows with the WPF workload/runtime support.

Build the solution:

```powershell
dotnet build
```

Run the desktop app:

```powershell
dotnet run --project src/BEYOND_THE_GATE/BEYOND_THE_GATE.csproj
```

## Release process
Create and push a version tag such as `v1.0.0`. GitHub Actions will build the Windows x64 packages and publish a GitHub Release.

> The updater and release workflow are being introduced in the initial development stage. Until the first release is published, the app has no update package to download.
