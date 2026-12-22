# DUGA dark setup

The installer front end is native WPF, with a PerMonitorV2 DPI manifest, English/Russian language controls and a verified embedded NSIS package. Build from the repository root using `build-installer.ps1` after building DUGA. The NSIS script remains in the root.

The installer runs per user, does not require administrator rights, and preserves the existing DUGA configuration and shortcut archive. The installed application and uninstaller remain separate from this front end.
