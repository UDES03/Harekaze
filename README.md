# Harekaze 0.2 | 晴風
Extract the ZIP and run Harekaze.exe on Windows. Unsigned local build. Scans run at launch and on Scan again. No installation, background service, hardware vendor app or administrator access required.

Select a tile for the path and, for eligible C drive games, a rough migration estimate. Check the launcher for move support. No files are moved. The map scales up to 12 largest positive folder sizes within the selected drive filter. Small tiles may lack labels. The list covers all measured folders. Folders opens a folder picker. Choose a separate folder to add it or reselect a custom folder to remove it from future scans.

Compare with selects a previous scan, including v0.1 XML history. Orange means growth, cyan means shrinkage. The footer counts increases of 1 GiB or more at scan time. A dash means no comparable complete measurement. Skipped counts include links and inaccessible branches. Missing roots and removed folders are omitted. This is a targeted inventory. Logical file sizes may differ from space recovered. Game aliases use folder names.

History and custom paths stay in %LOCALAPPDATA%\Harekaze\Storage. No network calls or cleanup. Large folder scans and long histories can take time.

## Development journal
0.1 | C# Windows Forms scanner and timestamped XML snapshots.
0.2 | Interactive map, folder picker, drive filter, baseline selection and growth summary. Build with build.ps1 from this directory. Harekaze.exe --test performs a local scan and writes isolated snapshots and a preview under test-data plus test-report.txt. Never distribute these.
Next | Hardware monitoring. Keep the app vendor independent. Consider history retention, finer drill-down and UI transitions.
