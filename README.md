# DUGA 2.74

**A desktop launcher built around an orb, not a window full of icons.**

Developed by [Daniil Lobachev (ArchangelD)](https://github.com/ArchangelD) · [MIT License](LICENSE)

[Русский](README.ru.md) · [Quick start](docs/quick-start.md) · [Changelog](CHANGELOG.md)

![DUGA opening its radial shortcut rings](docs/screenshots/arc-reveal.gif)

## Download

| Package | Description |
| --- | --- |
| [Setup](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA-Setup-2.74.exe) | Dark, bilingual installer for Windows; adds shortcuts and an Installed apps entry. |
| [Portable EXE](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA.exe) | Run without installing. |

[Release notes and SHA-256 checksums](https://github.com/ArchangelD/DUGA/releases/tag/v2.74) · [All releases](https://github.com/ArchangelD/DUGA/releases)

Both packages run the same application. Tested on Windows 11. The installer does not require administrator privileges. The executables are unsigned; check both against `SHA256.txt` from the release. Exit any running DUGA from its tray menu before upgrading. For extra safety, export a layout backup first.

## Features

- Arrange apps, files, folders and virtual groups across up to three rings. Open multiple groups, scroll rings independently, and drag shortcuts into place.
- Keep favorites within reach, search with **Ctrl+Shift+F10**, import desktop shortcuts in batches, repair broken targets and export or restore your layout.
- Create independent widgets from the tray's **Widgets** menu, including on different monitors.
- Personalize the orb, spacing, ray length, shortcut size, icon look and contrast. Layout adapts when space is limited.
- Choose from eight orb materials, select reflection patterns and optionally let reflected colors follow the wallpaper. Turn on live reflections for subtle movement while the orb is still.
- Choose hover, click or shortcut-key activation, optional 30-second auto-collapse, and different unfolding animations. English and Russian are available.

## What's new since 2.48

**Liquid material transitions.** Switch orb styles with a smooth 450 ms transformation.

![Orb material transition](docs/screenshots/material-morph.gif)

**Responsive icons.** Shortcuts and settings icons have a subtle enlargement and moving highlight ring on hover, with refined circular outlines and improved high-DPI icon rendering. Windows reduced-motion settings are respected.

![Highlight ring on hover](docs/screenshots/hover-rim.gif)

See the [changelog](CHANGELOG.md) for additional improvements to positioning, rendering and animations.

## Getting started

1. Open the orb to reveal shortcuts. Right-click it for settings.
2. Drag a file or folder from File Explorer onto a second-ring shortcut to create a third ring.
3. Scroll inside the ring you want to move. Right-click a shortcut for its action menu.
4. To change the orb's appearance and reflections, use **Appearance → Orb style**. Reveal behavior and animations are under **Appearance → Reveal**.
5. The tray menu provides widget management, startup and exit.

[Full quick start](docs/quick-start.md) · [Third-ring screenshot](docs/screenshots/third-ring.png)

## Build from source

On Windows, open PowerShell in the repository root:

```powershell
.\build.ps1
```

This builds the application using .NET Framework and WPF. The default output is `dist\DUGA.exe`; no external NuGet packages are needed.

With NSIS 3.11 available, build the installer:

```powershell
.\build-installer.ps1 -AppExe .\dist\DUGA.exe -Version 2.74
```

See [installer notes](installer/README.md).

## License

[MIT](LICENSE) © 2026 Daniil Lobachev.
