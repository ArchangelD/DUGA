# DUGA 2.81

**A desktop launcher built around an orb, not a window full of icons.**

Developed by [Daniil Lobachev (ArchangelD)](https://github.com/ArchangelD) · [MIT License](LICENSE)

[Русский](README.ru.md) · [Quick start](docs/quick-start.md) · [Changelog](CHANGELOG.md)

![DUGA opening its radial shortcut rings](docs/screenshots/arc-reveal.gif)

## Download

| Package | Description |
| --- | --- |
| [Setup](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA-Setup-2.81.exe) | Dark, bilingual installer for Windows; adds shortcuts and an Installed apps entry. |
| [Portable EXE](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA.exe) | Run without installing. |

[Portable ZIP](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA-2.81-portable.zip) (optional archive with the portable EXE, checksum and third-party license).

[SHA256.txt](https://github.com/ArchangelD/DUGA/releases/download/v2.81/SHA256.txt)

[Release notes and SHA-256 checksums](https://github.com/ArchangelD/DUGA/releases/tag/v2.81) · [All releases](https://github.com/ArchangelD/DUGA/releases)

Both packages run the same application. Tested on Windows 11. The installer does not require administrator privileges. The executables are unsigned; check both against `SHA256.txt` from the release. Exit any running DUGA from its tray menu before upgrading. For extra safety, export a layout backup first.

## Features

- Arrange apps, files, folders and virtual groups across up to three rings. Open multiple groups, scroll rings independently, and drag shortcuts into place.
- Keep favorites within reach, search with **Ctrl+Shift+F10**, import desktop shortcuts in batches, repair broken targets and export or restore your layout.
- Create independent widgets from the tray's **Widgets** menu, including on different monitors.
- Personalize the orb, spacing, ray length, shortcut size, icon look and contrast. Layout adapts when space is limited.
- Choose from eight orb materials, select reflection patterns and optionally let reflected colors follow the wallpaper. Turn on live reflections for subtle movement while the orb is still.
- Choose hover, click or shortcut-key activation, optional 30-second auto-collapse, and different unfolding animations. English and Russian are available.

## What's new since 2.74

**Make each shortcut your own.** The offline Phosphor gallery contains 1,512 vector icon designs with 11 rendering styles, including thin, filled, two-color, gradient and vivid outlines. Search in English or Russian, choose colors for each shortcut independently, and see a live preview before applying. Original Windows icons and the eight built-in presets remain available.

![DUGA's built-in Phosphor icon gallery](docs/screenshots/phosphor-picker.png)

[Preview the 11 icon styles](docs/screenshots/icon-styles.png)

**Fold everything with one right-click.** Right-click the center orb while any rings are open to fold all of them, including parallel and nested groups. The orb remains visible in place. Right-click it again when closed to open settings.

![One right-click folds all open circles](docs/screenshots/collapse-all.png)

**Choose your hover effect.** Circular highlight, soft zoom, pulse or no animation, independently of the unfolding effect.

![Selectable icon hover effects](docs/screenshots/hover-rim.gif)

**Stable ring layouts.** Existing ancestors stay in place when a nested ring opens. The new branch adapts to available space, retaining its parent's outward direction where it fits. The optional blur backdrop uses refined physical-monitor bounds, including one-pixel edge fitting; compositor or display-dependent seams may still differ.

Previous improvements, including the 450 ms liquid material transition, remain available.

![Orb material transition](docs/screenshots/material-morph.gif)

See the [changelog](CHANGELOG.md).

## Getting started

1. Open the orb to reveal shortcuts. Right-click the center to fold all open rings; right-click the closed orb for settings. Middle-click the orb to show its tray-hide cross.
2. Drag a file or folder from File Explorer onto a second-ring shortcut to create a third ring.
3. Scroll inside the ring you want to move. Right-click any shortcut for its action menu; choose **Change icon** to open the icon editor.
4. To change the orb's appearance and reflections, use **Appearance → Orb style**. Reveal behavior and animations are under **Appearance → Reveal**; choose **Hover animation** there separately.
5. The tray menu provides widget management, startup and exit.

[Full quick start](docs/quick-start.md) · [Third-ring screenshot](docs/screenshots/third-ring.png)

## Build from source

On Windows, open PowerShell in the repository root:

```powershell
.\build.ps1
```

This builds the application using .NET Framework and WPF. The default output is `dist\DUGA.exe`; no external NuGet packages are needed. The included Phosphor asset pack and bilingual index are embedded in the EXE, so the icon gallery works offline.

With NSIS 3.11 available, build the installer:

```powershell
.\build-installer.ps1 -AppExe .\dist\DUGA.exe -Version 2.81
```

See [installer notes](installer/README.md).

## License

[MIT](LICENSE) © 2026 Daniil Lobachev.

The embedded [Phosphor Icons](https://phosphoricons.com/) vector artwork is MIT-licensed, © 2023 Phosphor Icons. The [complete third-party MIT notice](Assets/Phosphor-LICENSE.txt) is included in the repository and embedded in DUGA.
