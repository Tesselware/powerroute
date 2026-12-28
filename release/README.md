# Release 0.3.0

PowerRoute 0.3.0 is a local Windows 11 release from Tesselware Labs with previewed plan switching, backup, undo and a self-contained installer EXE.

## Expected assets

- `PowerRoute-0.3.0-win-x64.zip` from `scripts\package.ps1` and `PowerRoute-0.3.0-win-x64-self-contained.zip` from `scripts\package.ps1 -SelfContained`
- `PowerRoute-0.3.0-Setup.exe` from `scripts\build-installer.ps1`

## Reproduce the release

```powershell
.\scripts\package.ps1 -SelfContained
.\scripts\build-installer.ps1
```

The app and installer are built with `dotnet publish`, `Release` configuration and `win-x64` runtime. The installer embeds the self-contained PowerRoute ZIP. The package includes the executable, LICENSE, privacy note and release README.

## Release verification

```powershell
dotnet clean .\PowerRoute.sln --configuration Release
dotnet build .\PowerRoute.sln --configuration Release
dotnet test .\PowerRoute.sln --configuration Release --no-build
```

The 0.3.0 release can change the active Windows plan after preview and confirmation. It includes a self-contained installer and does not send telemetry.






