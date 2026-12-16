# Harekaze 0.3.1 | 晴風
Extract the ZIP and run Harekaze.exe on Windows. Unsigned local build. Windows x64. Hardware opens first. Select Storage for the first disk scan and Scan again to refresh it.

## Gaming overlay
Start Harekaze, click Overlay and minimise the dashboard. Use the arrow beside Overlay to select a monitor and corner. Position is saved locally in overlay.txt alongside storage history. The overlay starts off each launch. It ignores mouse clicks and stays separate from the game. Use windowed or borderless fullscreen. Exclusive fullscreen and games that block overlays may hide it. No hooks or injection into game processes.

Ctrl + Alt + F10 toggles visibility. Ctrl + Alt + F11 cycles corners. Hover the buttons to check global shortcut availability. If Windows denies registration, use the shortcuts with Harekaze focused or use the buttons. Pause freezes both displays. Closing the main app closes the overlay.

## Hardware
Hardware samples Windows CPU busy time and physical RAM plus the first NVIDIA GPU through the system NVML driver every two seconds. The CPU needs two readings. A dash means unavailable. GPU fan is reported as a percentage, not RPM. CPU temperature is unsupported. Chart history stays in memory for up to two minutes. Pause freezes the readings. Reset chart clears them. With the overlay hidden, switching to Storage stops sampling and returning resumes it. No tuning or automatic hardware changes. No installation, background service, hardware vendor app or administrator access required.

Select a tile for the path and, for eligible C drive games, a rough migration estimate. Check the launcher for move support. No files are moved. The map scales up to 12 largest positive folder sizes within the selected drive filter. Small tiles may lack labels. The list covers all measured folders. Folders opens a folder picker. Choose a separate folder to add it or reselect a custom folder to remove it from future scans.

Compare with selects a previous scan, including v0.1 XML history. Orange means growth, cyan means shrinkage. The footer counts increases of 1 GiB or more at scan time. A dash means no comparable complete measurement. Skipped counts include links and inaccessible branches. Missing roots and removed folders are omitted. This is a targeted inventory. Logical file sizes may differ from space recovered. Game aliases use folder names.

History and custom paths stay in %LOCALAPPDATA%\Harekaze\Storage. No network calls or cleanup. Large folder scans and long histories can take time.

## Development journal
0.1 | C# Windows Forms scanner and timestamped XML snapshots.
0.2 | Interactive map, folder picker, drive filter, baseline selection and growth summary. Build with build.ps1 from this directory. Harekaze.exe --test performs a local scan and writes isolated snapshots and a preview under test-data plus test-report.txt. Never distribute these.
0.3 | Monitor.cs adds live hardware charts. Test mode exercises the timer, pause, reset and navigation and saves local sensor readings under test-data.
0.3.1 | Overlay.cs adds a separate Windows HUD. Test mode also validates window styles, minimisation and visibility, and records shortcut registration results locally.
Next | Gaming connection comparisons. Keep the app vendor independent. Consider history retention, finer drill-down and UI transitions.
