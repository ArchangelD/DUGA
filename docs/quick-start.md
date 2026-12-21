# Quick start

[Русский](quick-start.ru.md) · [Project overview](../README.md)

## Launch

1. Download `DUGA.exe` and `SHA256.txt` from the DUGA 2.47 release into one folder.
2. In PowerShell, run `Get-FileHash .\DUGA.exe -Algorithm SHA256` and match the result against `SHA256.txt`. A checksum verifies the bytes match the listed release, not who authored it.
3. Exit an older DUGA instance via the tray, then run the new file. If you use startup, point it at the new copy from this version’s tray menu. DUGA doesn’t need an installer.

## Organize shortcuts

- Right-click the orb to open settings. Left-click the tray icon to show DUGA again.
- To make a third ring, open a group and drop a file or folder from File Explorer onto a shortcut on the second ring. Click that parent shortcut to open or close its third ring.
- Use the wheel over the ring you want to move. A visible arc can also be dragged to scroll where supported.
- Right-click a shortcut and choose **Add to favorites** to pin it below the orb.
- Press `Ctrl+Shift+F10` to search. In **Manage shortcuts**, use **Import from desktop** for batches or **Broken shortcuts** to relink local targets.

Backup files store the layout and references to shortcuts, not copies of the applications, photos, or folders they point to. Paths may need updating on another PC.
