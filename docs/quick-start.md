# Quick start / DUGA 2.81

[Русский](quick-start.ru.md) · [Overview](../README.md)

## Install or run portable

1. Download the [dark installer](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA-Setup-2.81.exe) or [portable EXE](https://github.com/ArchangelD/DUGA/releases/download/v2.81/DUGA.exe), plus [SHA256.txt](https://github.com/ArchangelD/DUGA/releases/download/v2.81/SHA256.txt).
2. In PowerShell, check the hash of the file you downloaded:
   ```powershell
   Get-FileHash .\DUGA-Setup-2.81.exe -Algorithm SHA256
   # Or, for portable:
   Get-FileHash .\DUGA.exe -Algorithm SHA256
   ```
   Compare the hash with the corresponding filename in `SHA256.txt`. A checksum verifies file contents, not publisher identity. The executables are unsigned.
3. Exit the previous DUGA via its tray menu. Start the installer or directly run the portable EXE. The installer adds Start menu shortcuts, an Installed apps entry and an optional desktop shortcut, without administrative rights.
4. Use the tray menu to start DUGA with Windows or manage independent widgets across monitors. To uninstall, use Windows **Settings → Apps → Installed apps**. Your configuration and shortcut archive are stored separately. Export a backup before updating or uninstalling, if you want an additional copy.

## Organize shortcuts and appearance

- Right-click the center orb with any rings open to fold them all. Right-click the closed orb to open settings. **Back** still goes one level back. Middle-click the orb to show the tray-hide cross; left-click the tray icon to show DUGA again.
- Drop files or folders from File Explorer onto a second-ring shortcut to create a third-level group. Click its parent shortcut to open or close it.
- Scroll the ring you wish to browse. Where supported, drag its arc to scroll.
- Use the shortcut's right-click menu to add favorites or choose **Change icon**. Use **Ctrl+Shift+F10** for shortcut search.
- Open **Manage shortcuts** for desktop import or broken shortcut repair.
- In **Appearance → Orb style**, choose a material, reflection pattern and wallpaper or live reflections. **Appearance → Reveal** contains opening behavior and animation preferences; select **Hover animation** to choose Circular, Soft zoom, Pulse or No animation.

### Choose a custom icon

1. Right-click a shortcut at any level and select **Change icon**.
2. Keep the original icon, use one of the eight built-in presets, or search the Phosphor gallery in English or Russian.
3. Choose one of 11 styles. Use the primary color picker and, for Two colors or Gradient, the secondary color picker. Manual colors stay when changing styles; **Auto palette** restores style defaults.
4. Review the preview and click **Apply**. **Cancel** leaves the shortcut unchanged. Select **Original icon** to remove a custom icon from a linked shortcut. For a virtual group, choose one of the built-in presets instead.

![Icon editor](screenshots/phosphor-picker.png)

Backups preserve layout and shortcut references, not the contents of the applications, folders or files they launch. You may need to relink targets on another PC.
