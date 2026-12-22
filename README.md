# DUGA

[Русский](README.ru.md) · [Quick start](docs/quick-start.md)

DUGA is a radial shortcut launcher for Windows. Open the orb to launch a favorite or browse files, folders, and apps on up to three rings.

![DUGA unfolding its three rings](docs/screenshots/DUGA-reveal.gif)

[View the full third-ring screenshot](docs/screenshots/third-ring.png)

## Download and get started

Choose a package from [Releases](https://github.com/ArchangelD/DUGA/releases):

| Package | Use |
| --- | --- |
| `DUGA-Setup-2.47.exe` | Recommended for regular use: installs for the current Windows user, adds Start menu shortcuts and an Installed apps entry. |
| `DUGA.exe` | Portable version: run directly, without installation. |

Both contain the same DUGA 2.47 application. The matching checksums are `SHA256-Setup.txt` and `SHA256.txt`. See [Quick start](docs/quick-start.md).

Exit any running DUGA from its tray before installing or switching versions. After launch, drop a file, folder or shortcut onto a launcher icon, or open **Manage shortcuts → Import from desktop** for batch import. The installer preserves settings and shortcuts when updating or uninstalling.

Installation, reinstall, uninstall and the installed application self-test have passed on Windows 11. Both executables are unsigned.

## What you can do

- Open nested groups on three rings. Wheel-scroll an individual ring without moving the others.
- Pin up to six favorites below the orb without removing them from their original groups.
- Search shortcuts with `Ctrl+Shift+F10`. Hold Ctrl while pressing Enter in search to show a nested result on its ring.
- Use **Broken shortcuts** in the shortcut manager to relink missing local targets.
- Adjust icon size, arc spacing, ray length, contrast, and orb style. Optionally keep multiple arcs open.
- Switch between English and Russian in the tray menu. Use **Backup** in the orb settings to export or restore your layout.

![Shortcut manager on demonstration data](docs/screenshots/import.png)

## Build from source

On Windows, open PowerShell in the repository folder and run:

```powershell
.\build.ps1
```

The script uses the 64-bit Windows .NET Framework compiler and WPF assemblies. It produces `DUGA.build.exe`; no external NuGet packages are needed.

To build the installer after building the application, install NSIS 3.11 and run `.\build-installer.ps1 -AppExe .\DUGA.build.exe` (pass `-MakeNSIS` if NSIS is not on PATH).

Demo screenshots and animation use synthetic data. Windows and third-party application icons remain the property of their respective owners.

