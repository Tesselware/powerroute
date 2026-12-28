# Installer and portable package 0.3.0

## Portable ZIP

Run from the project root:

```powershell
.\scripts\package.ps1
.\scripts\package.ps1 -SelfContained
```

The commands create:

```text
artifacts\PowerRoute-0.3.0-win-x64.zip
artifacts\PowerRoute-0.3.0-win-x64-self-contained.zip
```

## Installer EXE

Build the self-contained installer:

```powershell
.\scripts\build-installer.ps1
```

The result is:

```text
artifacts\installer\PowerRoute-0.3.0-Setup.exe
```

The installer is a self-contained WPF bootstrapper. It embeds the self-contained ZIP, validates archive paths against Zip Slip, and installs per user at:

```text
%LocalAppData%\Programs\Tesselware\PowerRoute
```

The installer does not require administrator rights. It can launch PowerRoute after installation. The installed folder contains `install-manifest.json` and `uninstall.ps1`.

Uninstall by running `uninstall.ps1` from the installed folder. The uninstall script removes application files and keeps `%LocalAppData%\Tesselware\PowerRoute\local-state.json` so the user history remains available.

## Known limitations

- The installer is not code-signed in version 0.3.0.
- The self-contained installer includes the .NET runtime and is large.
- Windows SmartScreen may show a warning for unsigned builds.
- MSIX and MSI are not part of this release.
