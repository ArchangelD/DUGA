# Quick start

[Русский](quick-start.ru.md) · [Project overview](../README.md)

## Install or run portable

1. Download either **DUGA-Setup-2.48.exe** (installer) and **SHA256-Setup.txt**, or **DUGA.exe** (portable) and **SHA256.txt**, from the [DUGA releases](https://github.com/ArchangelD/DUGA/releases).
2. In PowerShell, run `Get-FileHash .\DUGA-Setup-2.48.exe -Algorithm SHA256` or `Get-FileHash .\DUGA.exe -Algorithm SHA256` and compare against the matching checksum. A checksum confirms the listed bytes, not who authored them.
3. Exit an older DUGA using the tray. Run the installer (no administrator rights required), or directly run the portable EXE. The installer adds Start menu shortcuts, an Installed apps entry and an optional desktop shortcut.
4. Launch DUGA. To start it with Windows, enable startup from DUGA’s tray or settings. Uninstall the installed version through Windows Settings → Apps → Installed apps. Your configuration and shortcuts remain.

## Organize shortcuts

- Right-click the orb to open settings. Left-click the tray icon to show DUGA again.
- To make a third ring, open a group and drop a file or folder from File Explorer onto a shortcut on the second ring. Click that parent shortcut to open or close its third ring.
- Use the wheel over the ring you want to move. A visible arc can also be dragged to scroll where supported.
- Right-click a shortcut and choose **Add to favorites** to pin it below the orb.
- Press `Ctrl+Shift+F10` to search. In **Manage shortcuts**, use **Import from desktop** for batches or **Broken shortcuts** to relink local targets.

Backup files store the layout and references to shortcuts, not copies of the applications, photos, or folders they point to. Paths may need updating on another PC.

