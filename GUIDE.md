# Harekaze user guide

## Startup animation

Under Settings > General choose First launch only, Every launch or Disabled. Starting minimised or in the tray skips the animation. Click the animation or press Escape to skip it.

After the single-instance check, pending settings recovery and preference loading, quick launches play the intro directly in the dashboard. If construction takes longer than 300 ms, a temporary loading window starts the animation and the dashboard continues the same timeline. Click or press Escape to skip the remaining animation, even while the dashboard is loading. The dashboard does not wait for sensor or device readings. The bottom line reflects the dashboard, sensor samples and device scan status during startup. Replay shows the animation without starting any hardware checks.

The four-second intro reveals one word every 180 ms, then holds the full wording for 1.2 seconds. Use Replay to preview the animation without restarting Harekaze.

## Community translations

Copy Harekaze-Translations.csv and name the copy for your language, for example Harekaze-fr-FR.csv. Open it as UTF-8 with comma separators and set the columns to text. Translate the English column into the empty Translation column. The last column shows Simplified Chinese for reference.

Keep the headers, row order, placeholders such as {0} and {1}, literal \n line breaks and | separators. Leave uncertain translations blank. Save as UTF-8 CSV and submit it in a pull request with the language and region. The file covers the app and installer string tables. Some generated messages are separate. Harekaze does not load CSV files at runtime.

## Dashboard window

Drag the compass, wordmark or empty header space to move the window. Double-click that space to maximise or restore. The three controls after Menu minimise, maximise or restore, and close the dashboard. The close button follows Settings > General > When closing. Alt+Space opens the Windows system menu.

## Storage startup
Select a tile or row and choose Open in Explorer. Double-clicking either also opens the folder. Press Enter with a table row selected for keyboard access.

Overview leaves saved folder comparisons on disk. The first visit to Storage reads them in the background. The daily scheduler checks the newest readable snapshot when needed. Older comparisons remain available, and the first Storage visit can take longer with a large history.

## Sensor Wall
Select Sensor Wall on Overview or press F11 to open it in the dashboard window. Drag the header to move the window or its edges to resize. The four arrows button or F11 toggles borderless fullscreen. Right-click Sensor Wall to go straight to fullscreen on a chosen display. The return arrow goes directly to Overview. Esc steps out of fullscreen first. The wall temporarily resumes paused readings. The dashboard keeps its previous position.

Use the sliders icon beside the return arrow to choose Full dashboard, Gaming focus or Storage and network focus. Toggle CPU threads and any combination of the four sensor rows. At least one row stays visible. Layout changes are saved immediately.

Pixel shift moves the wall by up to three pixels every two minutes. Select a dimming delay to darken the wall after 5 or 15 minutes without interaction on the wall. Select the same delay again to disable dimming. Move the pointer over the wall to wake it. Readings continue while dimmed. Neither feature changes monitor settings.

On Overview the clock meter compares the current GPU clock with its recent peak. The other meters show GPU power relative to its limit, VRAM occupancy and fan speed.

The dials show current CPU and GPU utilisation. The charts show up to 120 seconds of history, with averages and peaks calculated from available readings. Segmented meters show memory use, fan speed and GPU power relative to its current limit. Disk IOPS count requests of all sizes. System I/O fallback rates include non-disk activity. Neither runs a storage benchmark.

Internet ping measures the target selected in Connection. Jitter uses the current batch of replies. Select Off in Connection to disable checks on the wall as well.

The wall uses the monitoring interval. Windows supplies the processor clock, logical processor activity, memory and I/O. System I/O includes activity beyond physical disks and appears when disk counters are unavailable. Network speeds are for the active adapter. Board power is the NVIDIA GPU reading. CPU package power and temperature replace commit and available memory when Libre Hardware Monitor exposes compatible WMI sensors at entry. No additional driver is installed. Missing readings appear as dashes.

## Version and keyboard shortcuts
Open Menu > Settings > About for the release number, Copy version and shortcut reference. Change the sensor refresh interval under Monitoring.

## Settings backup
Save any edits first, then open Menu > Settings > Backup and choose Export backup. Keep the .harekaze file private. It contains unencrypted device names, pins and shortcut paths or URLs. Restoring shortcuts does not install the programs they reference.

Choose Restore backup with a trusted file. Cancel restore is available until the next launch. Use Menu > Exit and reopen Harekaze to apply. Restore replaces saved display and window preferences, dock layout, overlay position, device settings, network mode, electricity rate and storage schedule. Windows sign-in, scan folders, session tracking and history remain local.

Recovery copies are saved in %LOCALAPPDATA%\Harekaze\Storage\Backups before applying a restore. Choose Restore backup to browse them. A checksum detects damaged files but does not authenticate the source.

## Monitoring performance

The NVIDIA power limit is cached for up to ten seconds and cleared on disconnect. Live power draw, temperatures, utilisation and clocks follow your normal refresh interval. The overlay skips repaint requests when the selected values would display the same text.

### Optional frame-time comparison

Compare-FrameTimes.ps1 runs offline and does not record gameplay. Use the same game, graphics settings, FPS cap and repeatable benchmark sequence for each run. Warm up the game first. Export one CSV per run with a single game process and swap chain, using a column of frame intervals in milliseconds. Exclude loading screens. Use comma-separated columns and a decimal point.

1. Use a separate folder per comparison. Record at least three pairs, alternating which condition goes first. Exit Harekaze for each off run. Use one fixed Harekaze configuration for all on runs.
2. Name the files off-1.csv, on-1.csv, off-2.csv, on-2.csv and so on. Capture at least 71 seconds per run, starting from the same point. The script skips ten seconds and analyses the next sixty.
3. From the extracted folder run `.\Compare-FrameTimes.ps1 -Folder .\runs` in PowerShell. The default column is MsBetweenPresents. Use -Column FrameTime for exports that call it FrameTime, or -Application game.exe to isolate a named game.

The output reports average FPS from the mean frame interval and the 99th percentile frame time by nearest rank. Negative FPS changes and positive P99 changes indicate slower runs. Compare paired medians with individual run variation before drawing conclusions. These measurements describe frame delivery, not input latency.

## Background monitoring and display scaling
The dashboard sensor timer stops when minimised or hidden unless the overlay or a tracked game needs samples. Enabled battery checks, connection monitoring and the dock have separate schedules. If display.xml cannot be read, Harekaze tries the last valid display.xml.bak.

The dock and gaming overlay recheck their placement after display layout changes. Rendering still uses the system DPI. Windows may scale the app on a secondary monitor with a different DPI.

## Navigation and sound
The active tab is highlighted in Aero Glass and underlined in the other themes. Use the Overlay switch to show or hide the gaming display and its adjacent arrow to choose a screen and corner. Pause and Reset chart sit inside Overview. Scan again and Folders appear on Storage.

Open Sound from the dock or Sound mixer from Menu. The mixer reads devices and sessions when opened or refreshed. Level and mute changes apply immediately. Choosing an input or output requests the Windows console and multimedia defaults, leaving the communications role alone. Apps may use their own device overrides. The mixer lists sessions on the selected default playback endpoint and may show multiple rows for one application. Use Refresh after changing devices or starting an app. If device switching or session access is unavailable, use Windows Sound. The mixer does not record audio.

## Settings
Open Menu > Settings. General covers startup, minimising and closing. Appearance includes the style selector, accent and overlay preview. Monitoring controls sensor timing, connection checks, battery monitoring and daily folder scans. Overlay controls session tracking, layout, automatic display, opacity and sensor selection. Select Compact layout to edit its one-row list. Clear it to edit the standard two-row list. Each list retains at least one sensor. About lets you change the dock, overlay and corner shortcuts, the Sensor Wall key and the drag modifier. The shortcut examples below are defaults. Dock controls activation, behaviour and placement. Save settings applies changes across pages. Cancel discards them. The existing dock and dashboard shortcuts remain available.

## Closing the dashboard
X and Alt+F4 ask whether to minimise to the tray or exit. Select Don't ask again to remember either action. Cancel leaves the dashboard open. Change the choice in Menu > Settings > General > When closing. The minimise button has its own setting. Menu > Exit closes the app directly.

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
Exit earlier copies through the tray before updating. Run the Windows x64 setup executable to install under your user profile and add a Start menu shortcut. Run setup again for updates or choose No and confirm removal. Settings and history stay in your profile. For portable use, run Harekaze.exe directly.

Choose Menu > Settings > Appearance. The styles are Harekaze Modern (default), OLED Black, Aero Glass and Sakura Light. Choose an accent and save. Reset appearance restores Harekaze Modern with Cyan.

In Settings > General, Start minimised opens a normal launch on the taskbar. Enable Minimise to the system tray as well to start hidden in the tray. Opening Harekaze again restores the dashboard. Start in tray at Windows sign-in is a separate option. Enable it from your preferred installed or portable copy. Disable it before moving a portable copy. While hidden in the tray, dashboard sensor polling pauses unless the overlay, a recording or an active game session needs it. Battery monitoring runs independently.

## Aero Glass preview
Select Aero Glass in Appearance to keep your current accent with a glass finish. The preview styles all four main tabs and shared buttons. Battery meters use live readings only. Glass reflections are drawn locally with a cached bitmap, not a live view of the desktop. Aero Glass also styles the gaming overlay and battery strip. Appearance previews your pinned devices or a labelled example when none are pinned. No additional animation timers or software are required.

## Reliability
Close older releases before starting this build. Launching a second copy in the same Windows session signals the existing window to return. Exit from the tray before changing builds. The isolated --test command can still run when the main app is open.

Harekaze reuses the NVIDIA connection between readings. Failed initialisation and loss of core GPU sensors trigger delayed retries. Hidden Activity windows skip refreshes.

After a second successful session save, games.xml.bak contains the prior checkpoint. If games.xml becomes unreadable, Harekaze tries the backup with tracking disabled. Review it before enabling tracking again. The next save preserves the damaged original under a timestamped name. If both copies are unreadable, session writes are blocked to protect them.

## Activity
Open Menu > Activity. Enable Game sessions tracking to collect new data. Existing v0.7 history loads automatically. Choose a game and the last 7, 30 or 90 calendar days. The chart groups by local session start date and refreshes every 15 seconds. Hover for details. Playtime includes background time. GPU load is averaged across valid samples. Power is weighted by measured seconds. Entire overlapping sessions are omitted from energy and power calculations to avoid double counting. Missing data is shown as a dash.

Enter your usage charge in Australian cents per kWh. For example, 40 represents A$0.40 per kWh. Zero disables the cost estimate. One rate applies across the selected period. It covers measured GPU board energy only, excluding the rest of the computer, power supply losses and daily fees. The rate is stored locally in Sessions/rate.txt.


## Game sessions
Choose Menu > Game sessions > Enable tracking once. This preference persists. While Harekaze is running, it checks local process names every five seconds against the game list. Select Game list to review the built-in matches and add or remove custom executable names. Pick the actual game, not a launcher. Only the file name is used. Matching names from other folders will also count.

Playtime starts at detection, includes time in menus and in the background, and ends when the game closes, tracking stops or Harekaze exits. Gaps longer than 15 seconds split sessions. Date filters include sessions started in the selected calendar days plus current sessions. Overlapping titles count separately. GPU samples cover the entire board, so overlapping energy estimates should not be added together. Power integration skips missing samples and intervals over six seconds. Pausing the dashboard does not stop active game tracking. Use Stop tracking in the session window to end it.

History and preferences stay in %LOCALAPPDATA%\Harekaze\Storage\Sessions\games.xml. Active sessions are saved roughly every 30 seconds. Unfinished entries are marked interrupted on reload. No raw process list, window titles or paths are saved.

## Display and tray
The app renders at system DPI. Restart it after changing Windows scaling. A second monitor at a different scale can still look soft.
Enable Menu > Minimise to tray, then minimise normally. Double-click the compass to restore or right-click for controls. Closing exits. The preference is stored in the local settings folder. The overlay stays open while minimised.

## Language

Choose English or 简体中文 under Settings > General > Language, then save. The app defaults to English. The installer uses your saved preference or the Windows display language. Reopen any tools already open when switching languages to refresh their titles. Technical diagnostics, some live summaries and messages from Windows may remain in English.

简体中文：打开“设置 > 常规 > 语言”，选择“简体中文”，然后点击“保存设置”。


## Overlay

Optional OLED pixel shift in Settings > Overlay moves the overlay and battery strip by up to two physical pixels every two minutes. It defaults to off and leaves saved positions unchanged.
Start Harekaze, click Overlay and minimise the dashboard. Use the arrow beside Overlay to choose Follow game display (default) or select a fixed monitor and corner. A fixed choice takes priority. Follow mode moves the overlay to the foreground tracked game on the next detection check, even when session logging is off. If no tracked game is detected it uses the dashboard display. Position is saved locally in overlay.txt alongside storage history. Enable Menu > Settings > Overlay > Show overlay for tracked games to automatically show the HUD within about five seconds. Harekaze must be running. Edit matches in Menu > Game sessions > Game list. Logging is optional. When the last game closes, an automatically opened HUD closes too. A manually opened HUD stays open. Hiding the HUD manually suppresses automatic reopening until all games exit. It ignores mouse clicks and stays separate from the game. Use windowed or borderless fullscreen. If the game is missing from the list, add its running executable or choose a fixed display and toggle Overlay manually. Exclusive fullscreen and games that block overlays may hide it. No hooks or injection into game processes.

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
Overview opens the hardware monitor. Use Connection → Ping target to select 1.1.1.1 (default), 8.8.8.8, 9.9.9.9 or a custom IPv4 address. Changing targets starts a new chart. Hover over a recent check to see its destination. Some hosts ignore ICMP, and game latency can differ. Connection checks the chosen endpoint and, when available, the gateway on the preferred route every two seconds. The default Games + tab + Wall runs during detected games or while Connection or Sensor Wall with the latency row is visible. This uses the game list even with session tracking disabled. Select Always for background checks or Off to stop automatic probes.

Jitter averages absolute changes between successive replies. No reply counts ICMP timeouts and excludes probe errors. Neither confirms packet loss at a game server. The chart flags changing latency when jitter exceeds 10 ms or public P95 exceeds the median by over 30 ms. Adapter traffic includes other apps. The latest 20 windows of up to 60 samples, including activity names, are saved locally under Storage\Network\Health. Menu > Activity opens gaming analytics.

After five samples, Connection compares router jitter with internet jitter and missed replies when both are available. This can help distinguish local fluctuations from an unstable external path. It does not establish the cause or measure the game server. Older manual test files stay on disk.

## Devices
Open Devices. Once opened, detection refreshes every minute until exit. The list groups Windows HID interfaces by vendor and product ID, so identical devices or a shared receiver may appear as one entry. Live readings use standard HID fields or model-specific ASUS battery queries. Omni receiver channels appear separately with a short local identifier. Empty channels can appear even if no device is paired. Zero or invalid replies remain unknown. ROG support is experimental. The battery protocol reference is https://github.com/dvalfrid/rigstats/blob/main/docs/control-architecture.md . A receiver alone cannot confirm the mouse is awake. Use Rename to label a selected receiver. Save a blank name to reset it. Uncheck Hide empty Omni channels to see all channels. Click the star in the Taskbar column or press Space on a selected device to pin or unpin up to six readings. Pins persist and start monitoring on launch. Clear pins removes them all. The strip uses live readings only. A dash means no current reading. Rename long labels to save space. Tray warnings (default 15%, set to 0 to disable) require a live reading and a visible tray icon.
The wireless Beast X 4K (36A7:A887) uses direct battery readings. Close WLmouse, wake the mouse and select Refresh. Look for Beast X live. No capture driver is needed. Previously saved battery history is retained.
## Taskbar positioning
Pinned readings appear in a click-through strip over the primary horizontal taskbar, just left of the notification area. It follows Windows tray geometry and hides during fullscreen use or when the taskbar is offscreen. It does not reserve space in Explorer. If it overlaps an icon, adjust Tray gap (physical pixels) or pin fewer devices. No additional install is needed.
