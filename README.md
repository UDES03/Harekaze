# Harekaze 1.1 RC22 | 晴風
Extract the ZIP and run Harekaze.exe on Windows. Unsigned local build. Windows x64. Overview opens first. Select Storage to review snapshots or run a manual scan.

## Sensor Wall
Select Sensor Wall on Overview or press F11 to open it in the dashboard window. The four corners button or F11 toggles borderless fullscreen. Right-click Sensor Wall to go straight to fullscreen on a chosen display. The return arrow goes directly to Overview. Esc steps out of fullscreen first. The wall temporarily resumes paused readings. The dashboard keeps its previous position.

The wall uses the monitoring interval. Windows supplies the processor clock, logical processor activity, memory and I/O. System I/O includes activity beyond physical disks and appears when disk counters are unavailable. Network speeds are for the active adapter. Board power is the NVIDIA GPU reading. CPU package power and temperature replace commit and available memory when Libre Hardware Monitor exposes compatible WMI sensors at entry. No additional driver is installed. Missing readings appear as dashes.

## Version and keyboard shortcuts
Open Menu > Settings > About for the release number, Copy version and shortcut reference. Change the sensor refresh interval under Monitoring.

## Settings backup
Save any edits first, then open Menu > Settings > Backup and choose Export backup. Keep the .harekaze file private. It contains unencrypted device names, pins and shortcut paths or URLs. Restoring shortcuts does not install the programs they reference.

Choose Restore backup with a trusted file. Cancel restore is available until the next launch. Use Menu > Exit and reopen Harekaze to apply. Restore replaces saved display and window preferences, dock layout, overlay position, device settings, network mode, electricity rate and storage schedule. Windows sign-in, scan folders, session tracking and history remain local.

Recovery copies are saved in %LOCALAPPDATA%\Harekaze\Storage\Backups before applying a restore. Choose Restore backup to browse them. A checksum detects damaged files but does not authenticate the source.

## Release candidate checks
The dashboard sensor timer stops when minimised or hidden unless an active overlay, tracked game or energy recording needs sensor samples. Other enabled features such as pinned batteries, connection checks and the dock have their own schedules. The previous valid display.xml is retained as display.xml.bak on replacement. If display.xml cannot be read, Harekaze tries that backup.

The dock and gaming overlay recheck their placement after display layout changes. Rendering still uses the system DPI. Windows may scale the app on a secondary monitor with a different DPI.

## Navigation and sound
The active dashboard tab is underlined. Use the Overlay switch to show or hide the gaming display and its adjacent arrow to choose a screen and corner. Pause and Reset chart sit inside Overview. Scan again and Folders appear on Storage.

Open Sound from the dock or Sound mixer from Menu. The mixer reads devices and sessions when opened or refreshed. Level and mute changes apply immediately. Choosing an input or output requests the Windows console and multimedia defaults, leaving the communications role alone. Apps may use their own device overrides. The mixer lists sessions on the selected default playback endpoint and may show multiple rows for one application. Use Refresh after changing devices or starting an app. If device switching or session access is unavailable, use Windows Sound. The mixer does not record audio.

## Settings
Open Menu > Settings. General covers startup, minimising and closing. Appearance includes the style selector, accent and overlay preview. Monitoring controls sensor timing, connection checks, battery monitoring and daily folder scans. Overlay controls session tracking, layout, automatic display, opacity and sensor selection. Select Compact layout to edit its one-row list. Clear it to edit the standard two-row list. Each list retains at least one sensor. About lets you change the dock, overlay and corner shortcuts, the Sensor Wall key and the drag modifier. The shortcut examples below are defaults. Dock controls activation, behaviour and placement. Save settings applies changes across pages. Cancel discards them. The existing dock and dashboard shortcuts remain available.

## Closing the dashboard
X and Alt+F4 ask whether to minimise to the tray or exit. Select Don't ask again to remember either action. Cancel leaves the dashboard open. Change the choice in Menu > Settings > General > When closing. The minimise button has its own setting. Menu > Exit still exits directly unless a recording needs saving.

## Floating dock
Drag the grip to the left or right edge of the usable desktop and release to stack shortcuts vertically. Drag away to return to a horizontal bar. Settings > Dock also offers Left edge and Right edge. Short screens use icons with hover labels when needed.
Open Menu > Settings > Dock and enable the dock. Edge hover opens the bar anywhere within its hidden footprint, including the gap to the top or bottom of the work area. Always floating keeps the bar visible. The companion expands on hover or click and shrinks when you leave. Automatic shows the chibi for Sakura Light and the compass for other themes. Choose Harekaze or Chibi to keep a fixed appearance. Three sizes are available. Choose Chibi - Full Body for a seated companion at 100, 128 or 160 logical pixels. Hold Shift and drag to move her. She stays within the usable desktop so the taskbar remains accessible. Disable Animate chibi expressions for a still companion.

Drag the handle above the icons, Shift-drag a tile or drag the circle to move it. Position and mode are saved automatically. Choose Top centre or Bottom centre to reset a custom location. After a drag, hover over the saved location to reveal it. Companion hover extends 12 display-scaled pixels beyond the circle. Drag the expanded handle or Shift-drag a tile to move the companion as a small circle under the pointer. Hold Shift before approaching to drag the circle directly. After dropping, move away and back to expand it, or click immediately.

Ctrl + Alt + F9 hides the entire dock until you resume it with the shortcut or menu, change modes or restart Harekaze. To stay off after restart, uncheck Enable dock. If the shortcut is taken, use Hide dock or Resume dock in the menu.

Click Add for local apps, files, folders or HTTP(S) websites, or drag trusted shortcuts from Explorer. Drag tiles to reorder. Right-click to move or remove an item or restore missing defaults. Up to 12 items fit, including built-in actions. Removing a tile keeps the original file. Targets are saved locally in Storage\dock.txt. Avoid links containing private access tokens.

The dock pauses when the game detector finds a listed game, even with session logging off. Detection checks about every five seconds. Use Game sessions > Game list to add games. Disable the dock to stop edge polling and release its shortcut. Your layout stays saved.

## Local diagnostics
Open Menu > Diagnostics to review the latest ten runs, newest first. Copy report only when you want to share the text. Nothing is submitted automatically. The reports are in %LOCALAPPDATA%\Harekaze\Storage\Diagnostics. They include local timestamps, window and tray transitions, taskbar recreation broadcasts, long UI timer gaps, and managed exception types, codes and method names. Exception messages and source paths are omitted.

A run without a normal exit record is flagged at the next start. Forced termination, power loss or logging failures may leave no exception details. A timer gap can include sleep. A taskbar broadcast alone does not identify the cause of an interruption.

## Windows setup
Exit earlier copies through the tray before updating. Extract the ZIP and run HarekazeSetup.exe to install under your user profile and add a Start menu shortcut. Run setup again for updates or choose No and confirm removal. Settings and history stay in your profile. For portable use, run Harekaze.exe directly.

Choose Menu > Settings > Appearance. The styles are Modern Metro (default), OLED Black, Aero Glass and Sakura Light. Choose an accent and save. Reset appearance restores Modern Metro with Cyan.

Start in tray at Windows sign-in is optional. Enable it from your preferred installed or portable copy. Disable it before moving a portable copy. While hidden in the tray, dashboard sensor polling pauses unless the overlay, a recording or an active game session needs it. Battery monitoring runs independently.

## Aero Glass preview
Select Aero Glass in Appearance to keep your current accent with a glass finish. The preview styles all four main tabs and shared buttons. Battery meters use live readings only. Glass reflections are drawn locally with a cached bitmap, not a live view of the desktop. Aero Glass also styles the gaming overlay and battery strip. Appearance previews your pinned devices or a labelled example when none are pinned. No additional animation timers or software are required.

## Reliability
Close older releases before starting this build. Launching a second copy of 0.9.5 in the same Windows session signals the existing window to return. Exit from the tray before changing builds. The isolated --test command can still run when the main app is open.

The NVIDIA connection is reused between readings. Failed initialisation and loss of core GPU sensors trigger delayed retries. The tray and overlay keep the chosen sampling rate. Hidden analytics windows skip refreshes and the manual benchmark list is cached until its directory changes.

After a second successful session save, games.xml.bak contains the prior checkpoint. If games.xml becomes unreadable, Harekaze tries the backup with tracking disabled. Review it before enabling tracking again. The next save preserves the damaged original under a timestamped name. If both copies are unreadable, session writes are blocked to protect them.

## Sensor Wall
Select Sensor Wall on Overview or press F11 to open it in the dashboard window. The four corners button or F11 toggles borderless fullscreen. Right-click Sensor Wall to go straight to fullscreen on a chosen display. The return arrow goes directly to Overview. Esc steps out of fullscreen first. The wall temporarily resumes paused readings. The dashboard keeps its previous position.

The wall uses the monitoring interval. Windows supplies the processor clock, logical processor activity, memory and I/O. System I/O includes activity beyond physical disks and appears when disk counters are unavailable. Network speeds are for the active adapter. Board power is the NVIDIA GPU reading. CPU package power and temperature replace commit and available memory when Libre Hardware Monitor exposes compatible WMI sensors at entry. No additional driver is installed. Missing readings appear as dashes.

## Version and keyboard shortcuts
Open Menu > Settings > About for the release number, Copy version and shortcut reference. Change the sensor refresh interval under Monitoring.

## Settings backup
Save any edits first, then open Menu > Settings > Backup and choose Export backup. Keep the .harekaze file private. It contains unencrypted device names, pins and shortcut paths or URLs. Restoring shortcuts does not install the programs they reference.

Choose Restore backup with a trusted file. Cancel restore is available until the next launch. Use Menu > Exit and reopen Harekaze to apply. Restore replaces saved display and window preferences, dock layout, overlay position, device settings, network mode, electricity rate and storage schedule. Windows sign-in, scan folders, session tracking and history remain local.

Recovery copies are saved in %LOCALAPPDATA%\Harekaze\Storage\Backups before applying a restore. Choose Restore backup to browse them. A checksum detects damaged files but does not authenticate the source.

## Release candidate checks
The dashboard sensor timer stops when minimised or hidden unless an active overlay, tracked game or energy recording needs sensor samples. Other enabled features such as pinned batteries, connection checks and the dock have their own schedules. The previous valid display.xml is retained as display.xml.bak on replacement. If display.xml cannot be read, Harekaze tries that backup.

The dock and gaming overlay recheck their placement after display layout changes. Rendering still uses the system DPI. Windows may scale the app on a secondary monitor with a different DPI.

## Navigation and sound
The active dashboard tab is underlined. Use the Overlay switch to show or hide the gaming display and its adjacent arrow to choose a screen and corner. Pause and Reset chart sit inside Overview. Scan again and Folders appear on Storage.

Open Sound from the dock or Sound mixer from Menu. The mixer reads devices and sessions when opened or refreshed. Level and mute changes apply immediately. Choosing an input or output requests the Windows console and multimedia defaults, leaving the communications role alone. Apps may use their own device overrides. The mixer lists sessions on the selected default playback endpoint and may show multiple rows for one application. Use Refresh after changing devices or starting an app. If device switching or session access is unavailable, use Windows Sound. The mixer does not record audio.

## Settings
Open Menu > Settings from the dashboard or the tray. Choose a style and accent in Appearance and preview the overlay. Compact starts with GPU load, temperature and power. Other choices include CPU load, RAM, VRAM, GPU clock, fan percentage, power limit and VRAM clock. Opacity ranges from 40 to 100 percent. Sensor timing is shared by the dashboard, GPU session logging and the overlay. It does not change the network probe or game detection schedule.

Save settings applies changes and stores display preferences locally in Preferences/display.xml under Storage. Reset appearance restores navy, cyan, the full overlay and 94 percent opacity. Background options control minimising to the tray, game detection and battery polling when Harekaze opens. They do not register a Windows startup task.

## Analytics
Open Menu > Analytics. Enable Game sessions tracking to collect new data. Existing v0.7 history loads automatically. Choose a game and the last 7, 30 or 90 calendar days. The chart groups by local session start date and refreshes every 15 seconds. Hover for details. Playtime includes background time. GPU load is averaged across valid samples. Power is weighted by measured seconds. Entire overlapping sessions are omitted from energy and power calculations to avoid double counting. Missing data is shown as a dash.

Enter your usage charge in Australian cents per kWh. For example, 40 represents A$0.40 per kWh. Zero disables the cost estimate. One rate applies across the selected period. It covers measured GPU board energy only, excluding the rest of the computer, power supply losses and daily fees. The rate is stored locally in Sessions/rate.txt.

GPU profiles compares separate manual GPU efficiency runs in the selected period. The game filter applies to the automatic history above. Manual runs are matched by exact scene and GPU. Use Stock as the reference profile. FPS per watt divides estimated frames by joules for runs with an entered FPS. Manual benchmarks do not contribute to automatic session totals.

## Game sessions
Choose Menu > Game sessions > Enable tracking once. This preference persists. While Harekaze is running, it checks local process names every five seconds against the game list. Select Game list to review the built-in matches and add or remove custom executable names. Pick the actual game, not a launcher. Only the file name is used. Matching names from other folders will also count.

Playtime starts at detection, includes time in menus and in the background, and ends when the game closes, tracking stops or Harekaze exits. Gaps longer than 15 seconds split sessions. Date filters include sessions started in the selected calendar days plus current sessions. Overlapping titles count separately. GPU samples cover the entire board, so overlapping energy estimates should not be added together. Power integration skips missing samples and intervals over six seconds. Pausing the dashboard does not stop active game tracking. Use Stop tracking in the session window to end it.

History and preferences stay in %LOCALAPPDATA%\Harekaze\Storage\Sessions\games.xml. Active sessions are saved roughly every 30 seconds. Unfinished entries are marked interrupted on reload. No raw process list, window titles or paths are saved.

## Display and tray
The app renders at system DPI. Restart it after changing Windows scaling. A second monitor at a different scale can still look soft.
Enable Menu > Minimise to tray, then minimise normally. Double-click the compass to restore or right-click for controls. Closing exits. The preference is stored in the local settings folder. The overlay stays open while minimised.

## Optional frame test
Menu > Frame test lets you select a running window for up to 60 seconds of PresentMon sampling. Switch back to the game immediately. This requires the NVIDIA FrameView SDK bundled PresentMon and Windows trace access. No automatic elevation. The test reports application presents from the busiest swap chain, including time spent switching windows. Average FPS is 1000 divided by mean frame interval in milliseconds. The 1% low uses the mean of the slowest 1% of intervals. The chart shows peak milliseconds per column. These are post-test results, not live overlay FPS. Live game capture is unverified. Test mode checks maths using synthetic intervals.

## Language

Choose English, 简体中文 or 日本語 under Settings > General > Language, then save. The app defaults to English. The installer uses your saved preference or the Windows display language. Reopen any tools already open when switching languages to refresh their titles. Technical diagnostics, some live summaries and messages from Windows may remain in English.

简体中文：打开“设置 > 常规 > 语言”，选择“简体中文”，然后点击“保存设置”。

日本語：「設定 > 一般 > 言語」で「日本語」を選び、「設定を保存」を押してください。

## Overlay

Optional OLED pixel shift in Settings > Overlay moves the overlay and battery strip by up to two physical pixels every two minutes. It defaults to off and leaves saved positions unchanged.
Start Harekaze, click Overlay and minimise the dashboard. Use the arrow beside Overlay to select a monitor and corner. Position is saved locally in overlay.txt alongside storage history. Enable Menu > Settings > Overlay > Show overlay for tracked games to automatically show the HUD within about five seconds. Harekaze must be running. Edit matches in Menu > Game sessions > Game list. Logging is optional. When the last game closes, an automatically opened HUD closes too. A manually opened HUD stays open. Hiding the HUD manually suppresses automatic reopening until all games exit. It ignores mouse clicks and stays separate from the game. Use windowed or borderless fullscreen. Exclusive fullscreen and games that block overlays may hide it. No hooks or injection into game processes.

Settings > About offers F1 through F11 with Ctrl + Alt, Ctrl + Shift or Alt + Shift for global shortcuts. Sensor Wall uses a function key within the app. The companion drag modifier can be Shift, Ctrl or Alt. Reset shortcuts restores the defaults. By default Ctrl + Alt + F10 toggles visibility. Ctrl + Alt + F11 cycles corners. Hover the buttons to check global shortcut availability. If Windows denies registration, use the shortcuts with Harekaze focused or use the buttons. Pause freezes both displays. Closing the main app closes the overlay.

## Hardware
Hardware samples Windows CPU busy time and physical RAM plus the first NVIDIA GPU through the system NVML driver at the chosen sensor interval (two seconds by default). The CPU needs two readings. A dash means unavailable. GPU fan is reported as a percentage, not RPM. CPU temperature is unsupported. Chart history stays in memory for up to two minutes. Pause freezes the readings. Reset chart clears them. With the overlay hidden, switching to Storage stops sampling and returning resumes it. No tuning or automatic hardware changes. No installation, background service, hardware vendor app or administrator access required.

Select a tile for the path and, for eligible C drive games, a rough migration estimate. Check the launcher for move support. No files are moved. The map scales up to 12 largest positive folder sizes within the selected drive filter. Small tiles may lack labels. The list covers all measured folders. Folders opens a folder picker. Choose a separate folder to add it or reselect a custom folder to remove it from future scans.

Compare with selects a previous scan, including v0.1 XML history. Orange means growth, cyan means shrinkage. The footer counts increases of 1 GiB or more at scan time. A dash means no comparable complete measurement. Skipped counts include links and inaccessible branches. Missing roots and removed folders are omitted. This is a targeted inventory. Logical file sizes may differ from space recovered. Game aliases use folder names.

History and custom paths stay in %LOCALAPPDATA%\Harekaze\Storage. Storage makes no network calls and performs no cleanup. Large folder scans and long histories can take time.

## Overview and daily storage
Click the Storage, Connection and Devices cards to open their tabs. The connection card labels historical readings. The devices card shows live readings with the lowest batteries first. Hover for longer lists.

Fixed C and D drive space is checked every five minutes. A drive is flagged below 10% free or 10 GiB free. Daily folder scan is enabled by default while Harekaze is running. It checks once a minute for a snapshot at least 24 hours old and defers during detected games or recording. Switch it off on Storage. Opening Storage with no baseline starts the first scan. Scan again updates it manually. Changes of 1 GiB or more are highlighted against the selected snapshot, skipping incomplete measurements. No files are moved or deleted.

## Connection health
Overview opens the hardware monitor. Connection checks the public IPv4 endpoint 1.1.1.1 and, when available, the gateway on the preferred route every two seconds. The default Games + this tab runs during detected games or while Connection is visible. This uses the game list even with session tracking disabled. Select Always for background checks or Off to stop automatic probes. Off does not disable explicit manual tests.

Jitter averages absolute changes between successive replies. No reply counts ICMP timeouts and excludes probe errors. Neither confirms packet loss at a game server. The chart flags changing latency when jitter exceeds 10 ms or public P95 exceeds the median by over 30 ms. Adapter traffic includes other apps. The latest 20 windows of up to 60 samples, including activity names, are saved locally under Storage\Network\Health. Menu > Activity opens gaming analytics.

## Manual network tests
Open Menu > Advanced tools > Network tests in its own window. Changing dashboard tabs leaves the test running. Closing the test window stops an active test.
Choose a game and region (or type a custom label). Switch the accelerator yourself. Start with Direct, then repeat the same scenario with Mudfish, UU or a custom connection label. Labels never alter routing.
For game-only routing, select In-game readings and paste 10–60 ping values in milliseconds at regular intervals, separated by commas or spaces. The app cannot infer packet loss from these.
For automatic testing, select an IP or enter one IPv4 hostname. Start sends one ICMP echo per second for 60 samples to that target and optionally a selected gateway. Default gateways can belong to VPNs. A public address may bypass the game route. A timeout can reflect ICMP filtering. Red marks missed target replies. The amber line shows router response time. Simultaneous spikes are clues, not proof of where congestion occurred.
Median and P95 use successful responses. Jitter averages absolute changes between adjacent successful samples. Each comparison uses the latest Direct run matching the game label and IP or manual source. Automatic comparisons require at least 54 replies on both runs. History is local XML in the Network subfolder under Storage. Stop discards partial results.
## GPU efficiency
Open Menu > GPU efficiency. Name a repeatable scene, use Stock as the first profile and start a session. Play for at least a minute. Enter the average FPS measured over that same interval if available, then Stop and save. Zero leaves FPS blank. Repeat with a different profile name, the same scene label and identical game settings. Only the latest matching Stock session for that GPU and scene is used. Apply tuning separately. Harekaze never writes hardware settings.
Energy is estimated from GPU board power samples at the selected interval using trapezoidal integration, excluding intervals above six seconds and missing power readings. Peaks may be missed. Figures exclude the rest of the PC and wall conversion losses. History is local XML in the Power subfolder under Storage. Recording keeps sampling active on other tabs. Closing the session window hides it during recording. Use Menu to return and stop before exiting.
## Devices
Open Devices. Once opened, detection refreshes every minute until exit. The list groups Windows HID interfaces by vendor and product ID, so identical devices or a shared receiver may appear as one entry. Live readings use standard HID fields or model-specific ASUS battery queries. Omni receiver channels appear separately with a short local identifier. Empty channels can appear even if no device is paired. Zero or invalid replies remain unknown. ROG support is experimental. The battery protocol reference is https://github.com/dvalfrid/rigstats/blob/main/docs/control-architecture.md . A receiver alone cannot confirm the mouse is awake. Use Rename to label a selected receiver. Save a blank name to reset it. Uncheck Hide empty Omni channels to see all channels. Click the star in the Taskbar column or press Space on a selected device to pin or unpin up to six readings. Pins persist and start monitoring on launch. Clear pins removes them all. The strip uses live readings only. A dash means no current reading. Rename long labels to save space. Tray warnings (default 15%, set to 0 to disable) require a live reading and a visible tray icon.
The wireless Beast X 4K (36A7:A887) now uses a direct battery read. Close WLmouse, wake the mouse and select Refresh. Look for Beast X live. No capture driver is needed. Charging state is unknown. For the optional display fallback only, open WLmouse first. Open Troubleshooting, click Read WLmouse display, accept the prompt and switch to the unobstructed WLmouse main window within five seconds. The app checks the foreground window before reading a small percentage area using local Windows OCR. Confirm the result before saving. If it fails, select the row and enter the percentage yourself. Manual and confirmed display readings always show as saved. Up to 500 readings are stored in Peripherals/history.xml under the local Storage folder. No images or serial numbers are saved.
## Taskbar positioning
Pinned readings appear in a click-through strip over the primary horizontal taskbar, just left of the notification area. It follows Windows tray geometry and hides during fullscreen use or when the taskbar is offscreen. It does not reserve space in Explorer. If it overlaps an icon, adjust Tray gap (physical pixels) or pin fewer devices. No additional install is needed.

## Publishing from the Git checkout
Double-click Publish.cmd from the original repository with Git and GitHub CLI signed in. It builds the version tagged at the current clean master commit, tests an extracted ZIP, checks that UDES03/Harekaze is private, and pushes master and the current tag atomically. It creates a GitHub release using the matching CHANGELOG.md section. Existing releases are left alone. An interrupted upload may leave a draft to review. Use Publish.ps1 -DryRun for a local build without network access. The publisher stays in the checkout. Never stage local diagnostics or test output.
## Development journal
0.1 | C# Windows Forms scanner and timestamped XML snapshots.
0.2 | Interactive map, folder picker, drive filter, baseline selection and growth summary. Build with build.ps1 from this directory. Harekaze.exe --test performs a local scan and writes isolated snapshots and a preview under test-data plus test-report.txt. Never distribute these.
0.3 | Monitor.cs adds live hardware charts. Test mode exercises the timer, pause, reset and navigation and saves local sensor readings under test-data.
0.3.1 | Overlay.cs adds a separate Windows HUD. Test mode also validates window styles, minimisation and visibility, and records shortcut registration results locally.
0.3.2 | System DPI manifest, scaled layout, optional tray controls and experimental PresentMon benchmark. Tests cover hide and restore without creating an actual tray icon.
0.4 | Network.cs adds manual and automated route comparisons. Tests use synthetic results and an isolated loopback probe. Live network access is unverified.
0.5 | Energy.cs adds GPU session measurements and optional FPS per watt. GPU history is excluded from distribution.
0.5.1 | Constrain title labels to the branding area. Regression tests check every visible header button for overlapping controls.
0.6 | Peripherals.cs, optional display recognition, local history, release packaging and publishing.
0.6.1 | Read battery status from allowlisted ROG vendor interfaces and separate Omni channels. Tests use simulated replies.
0.6.2 | Rounded controls, named tray readings, device aliases, empty channel filter and adjustable battery warnings.
0.7 | Sessions.cs adds optional game detection and session history. Tests use the current process for enumeration and simulated game events for lifecycle checks.
0.8 | Analytics.cs adds daily trends, energy and cost estimates and matched GPU profile comparisons.
0.9 | Settings.cs adds persistent appearance, compact overlay, sampling speed and background preferences.
0.9.5 | Reuse NVML, reduce idle refresh work, signal an existing window on launch and recover the previous session checkpoint.
0.9.6 | Themed storage and dropdowns, a dedicated Peripherals tab and persistent taskbar battery pins.
0.9.7 | Personal receiver alias for Omni mouse 31D2. Rename overrides it.
0.9.9 | Native battery tray icons and optional automatic overlay with independent game detection.
0.9.10 | Restored the v0.9.8 named strip while retaining automatic gaming overlay launch.
0.9.11 | Accent-aware tables, improved dark button text and menu layout, and full Clear pins hit testing.
0.9.12 | Direct Beast X 4K battery status. Protocol notes in BatteryCheck/BeastX-4K.md.
0.9.13 | Optional Aero preview. Test mode checks cache reuse, persistence and switching back to the previous theme.
0.9.14 | Extend glass styling to Storage, Network and Peripherals. Keep saved readings distinct from live meters.
0.9.15 | Aero settings panels, secondary windows and charts.
1.0 RC1 | Portable prerelease with four coordinated glass palettes and border fixes. Keep the app vendor independent. Consider history retention, finer drill-down and UI transitions.
