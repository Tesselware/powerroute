# Installer and portable package

## Portable ZIP

Run from the project root:

```powershell
.\scripts\package.ps1
```

The command runs `dotnet publish` in Release mode for `win-x64` and creates `artifacts\PowerRoute-0.1.0-win-x64.zip`. The self-contained option creates `artifacts\PowerRoute-0.1.0-win-x64-self-contained.zip`.

The default package uses the installed .NET 8 Desktop Runtime. Build a self-contained package when the target machine may not have the runtime:

```powershell
.\scripts\package.ps1 -SelfContained
```

A self-contained package includes the .NET runtime and is larger.

## Inno Setup installer

The reproducible source is `installer\PowerRoute.iss`. To build the ZIP and compile the installer in one command:

```powershell
.\scripts\build-installer.ps1
```

The script looks for `ISCC.exe` in `PATH`. When Inno Setup is unavailable, the script finishes after creating the portable ZIP and reports that the `.iss` file remains available.

The installer uses a per-user path:

```text
%LocalAppData%\Programs\Tesselware\PowerRoute
```

It does not require administrator rights. The uninstaller removes installed application files. The local state in `%LocalAppData%\Tesselware\PowerRoute\local-state.json` is intentionally kept so an uninstall does not erase user history.

## Known limitations

- The installer is not code-signed in version 0.1.0.
- The default ZIP and installer need the .NET 8 Desktop Runtime.
- The self-contained ZIP avoids the runtime requirement but is larger.
- Windows SmartScreen may show a warning for unsigned builds.
- MSI and MSIX are not part of this release.



