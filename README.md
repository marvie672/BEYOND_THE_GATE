# BEYOND THE GATE

Windows WPF IELTS learning application and its self-updater.

## Projects
- `BEYOND_THE_GATE_2D/` — WPF desktop app (.NET 9)
- `BEYOND_THE_GATE_2D_Updater/` — separate Windows x64 updater
- `.github/workflows/release.yml` — GitHub Actions release pipeline

## First setup
The updater checks the latest GitHub Release at `marvie672/BEYOND_THE_GATE`.
Create a version tag (`v1.0.0`) after committing this source. GitHub Actions builds a self-contained app package and SHA-256 file and attaches both to the Release.

## Local build
On Windows with .NET 9 SDK:
```powershell
dotnet build .\BEYOND_THE_GATE_2D\BEYOND_THE_GATE.csproj
dotnet publish .\BEYOND_THE_GATE_2D\BEYOND_THE_GATE.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\artifacts\publish
dotnet publish .\BEYOND_THE_GATE_2D_Updater\BEYOND_THE_GATE.Updater.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\artifacts\updater
Copy-Item .\artifacts\updater\BeyondTheGate.Updater.exe .\artifacts\publish\
```

The app's progress data remains under `%LOCALAPPDATA%\BeyondTheGate` and is not part of the update package.
