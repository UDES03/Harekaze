# Harekaze 0.1 | Storage
Extract the ZIP and run Harekaze.exe on Windows. This is an unsigned local build. No installation or administrator privileges required. A scan runs on launch and on Scan again. Close the window to quit.

The first scan sets a baseline. Later scans show the largest increases first. Orange means growth, green means shrinkage. A dash means there is no comparable complete previous measurement. Skipped counts include links and inaccessible branches. Missing roots and removed folders are omitted. Sizes are logical file lengths, so compression and hard links can affect the space actually recovered. This is a targeted inventory, not a full disk audit.

History is stored as XML in %LOCALAPPDATA%\Harekaze\Storage until manually removed. It includes folder paths, byte totals, skipped counts and timestamps. No file contents, network requests, automatic cleanup or background service.

## Development journal
0.1 | Windows Forms, C# and .NET Framework. Collect measures selected C and D game directories and caches. Save writes timestamped snapshots. Delta compares matching paths. Run build.ps1 in this folder to rebuild. Run Harekaze.exe --test from a writable working directory for a real inventory, comparison checks, XML round trip and form construction. Test output stays in test-data and test-report.txt.

Next milestone: configurable roots, distinguish missing games from disconnected drives, and a history selector. Later: GPU session logging and connection comparisons. Keep scans local and read-only.
