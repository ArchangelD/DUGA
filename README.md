# DUGA

[Русский](README.ru.md) · [Quick start](docs/quick-start.md)

DUGA is a portable radial shortcut launcher for Windows. Open the orb to launch a favorite or browse files, folders, and apps on up to three rings.

![DUGA unfolding its three rings](docs/screenshots/DUGA-reveal.gif)

[View the full third-ring screenshot](docs/screenshots/third-ring.png)

## Get started

1. Download `DUGA.exe` and `SHA256.txt` from **Releases**. See [Quick start](docs/quick-start.md) to verify the download.
2. Run `DUGA.exe`. No installer is needed. If the orb is hidden, click DUGA’s system tray icon.
3. Drop a file, folder, or shortcut onto a launcher icon, or open **Manage shortcuts → Import from desktop** to bring over shortcuts in batches.

DUGA has been tested on Windows 11. The release executable is unsigned.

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

Demo screenshots use synthetic data. Windows and third-party application icons remain the property of their respective owners.

