# Release 0.1.0

PowerRoute 0.1.0 is a local read-only Windows 11 release from Tesselware Labs.

## Expected assets

- `PowerRoute-0.1.0-win-x64.zip` from `scripts\package.ps1` and `PowerRoute-0.1.0-win-x64-self-contained.zip` from `scripts\package.ps1 -SelfContained`
- `PowerRoute-0.1.0-Setup.exe` when Inno Setup is installed and `scripts\build-installer.ps1` succeeds

## Reproduce the release

```powershell
.\scripts\package.ps1 -SelfContained
.\scripts\build-installer.ps1 -SelfContained
```

The package is built from `src\PowerRoute.App\PowerRoute.App.csproj` with `dotnet publish`, `Release` configuration and `win-x64` runtime. The package includes the executable, LICENSE, privacy note and release README.

## Release verification

```powershell
dotnet clean .\PowerRoute.sln --configuration Release
dotnet build .\PowerRoute.sln --configuration Release
dotnet test .\PowerRoute.sln --configuration Release --no-build
```

The 0.1.0 release remains read-only. It does not change Windows power plans or send telemetry.

