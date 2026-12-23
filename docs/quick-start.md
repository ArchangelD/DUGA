# Quick start / DUGA 2.74

[Русский](quick-start.ru.md) · [Overview](../README.md)

## Install or run portable

1. Download the [dark installer](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA-Setup-2.74.exe) or [portable EXE](https://github.com/ArchangelD/DUGA/releases/download/v2.74/DUGA.exe), plus [SHA256.txt](https://github.com/ArchangelD/DUGA/releases/download/v2.74/SHA256.txt).
2. In PowerShell, check the hash of the file you downloaded:
   ```powershell
   Get-FileHash .\DUGA-Setup-2.74.exe -Algorithm SHA256
   # Or, for portable:
   Get-FileHash .\DUGA.exe -Algorithm SHA256
   ```
   Compare the hash with the corresponding filename in `SHA256.txt`. A checksum verifies file contents, not publisher identity. The executables are unsigned.
3. Exit the previous DUGA via its tray menu. Start the installer or directly run the portable EXE. The installer adds Start menu shortcuts, an Installed apps entry and an optional desktop shortcut, without administrative rights.
4. Use the tray menu to start DUGA with Windows or manage independent widgets across monitors. To uninstall, use Windows **Settings → Apps → Installed apps**. Your configuration and shortcut archive are stored separately. Export a backup before updating or uninstalling, if you want an additional copy.

## Organize shortcuts and appearance

- Right-click the orb to open settings. Left-click the tray icon to show DUGA.
- Drop files or folders from File Explorer onto a second-ring shortcut to create a third-level group. Click its parent shortcut to open or close it.
- Scroll the ring you wish to browse. Where supported, drag its arc to scroll.
- Use the shortcut's right-click menu to add favorites. Use **Ctrl+Shift+F10** for search.
- Open **Manage shortcuts** for desktop import or broken shortcut repair.
- In **Appearance → Orb style**, choose a material, reflection pattern and wallpaper or live reflections. **Appearance → Reveal** contains opening behavior and animation preferences.

Backups preserve layout and shortcut references, not the contents of the applications, folders or files they launch. You may need to relink targets on another PC.
