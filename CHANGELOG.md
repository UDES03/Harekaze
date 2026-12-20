# Harekaze release notes

## v1.3.0-beta.1

Harekaze 1.3 Beta 1 adds a configurable Sensor Wall and a skippable startup sequence. This is a prerelease. Version 1.2.0 remains the stable build.

- Open Sensor Wall with F11. The new dials show CPU and GPU load alongside two minutes of history, averages and peaks. Use the sliders to choose a preset or customise the visible rows.
- Enable pixel shifting or dim the wall after 5 or 15 minutes of inactivity. Both are optional.
- View latency and jitter from the Connection target. The default monitoring mode now includes Sensor Wall when its latency row is visible. Choose Off to disable automatic checks.
- See disk throughput and operations per second. When disk counters are unavailable, the wall labels the broader system I/O readings separately.
- Choose when the four-second intro plays under Settings > General. Click or press Escape to skip it. Tray and minimised launches bypass it.
- Improve Simplified Chinese labels and ROG model names. English and Simplified Chinese are available. Japanese is paused for review. Existing Japanese preferences fall back to English.
- Fix a Replay rendering error, a startup focus issue and a crash when exiting from the tray.

Exit Harekaze from the tray before updating. Choose the Windows x64 setup executable or extract the portable ZIP. Both builds are unsigned. Back up your settings under Settings > Backup before testing. The two builds share the same local profile.

## v1.2.0

Harekaze 1.2 brings a unified window header, a more reliable game overlay and a new Appearance preview.

- Choose Start minimised in General, or open a selected storage folder directly in Explorer.
- Use the overlay at 100% opacity. Choose a fixed monitor or follow the active tracked game in windowed or borderless mode.
- Preview the overlay and pinned battery readings together. The caption now clears the canvas in all four styles, and the Aero header draws a continuous glass border across the overlay controls.
- Find matching selection colours across Storage, Connection and Devices, plus an editable community translation template.

For Windows x64, choose the setup executable for a per-user installation or extract the portable ZIP. Exit the old version from the tray before updating. Settings and history are preserved. Both downloads are unsigned. SHA256SUMS.txt contains their checksums.

## v1.2.0-rc.2

- Give the overlay and battery strip a shared width and a flat, rounded preview background. Check the top edge across all four styles in both layouts.
- Choose a standalone Windows x64 installer or a smaller portable ZIP. Both downloads have SHA-256 checksums.
- Add screenshots and a separate user guide. Source is available from the release tag.

## v1.2.0-rc.1

- Fix an invisible overlay when starting at 100% opacity and restore full opacity after changing it.
- Use vertical bars between readings and include a community translation template.
- Check overlay placement on connected displays during self-tests.

## v1.2.0-beta.7

- Draw the Aero preview border once at the final size. Smooth the outer preview background and check both edges of the overlay and battery strip.

## v1.2.0-beta.6

- Match row highlights across Storage, Connection and Devices. Use glass gradients in Aero, translucent selection in Sakura and matching accent fills in Modern and OLED.
- Open the selected Storage folder in Explorer from the button, a double-click on the map or table, or Enter in the table.

## v1.2.0-beta.5

- Align both overlay previews and smooth the rounded edges. The live overlay and taskbar strip keep their own sizes.
- Align the Recent readings heading and battery history in Devices.
- Add Start minimised under Settings > General. Normal launches use the taskbar or tray according to the minimise preference.
- Keep the Diagnostics menu label short and retain interruption details in the local report.

## v1.2.0-beta.4

- Remove the native dashboard caption when opening Settings and other modal windows. Align the dock fields and use equal row spacing.
- Add Follow game display to the Overlay menu and preserve saved monitor choices. Recover the click-through overlay above a foreground topmost window without taking focus.
- Windowed and borderless games are supported. Exclusive fullscreen or game restrictions can still hide the overlay.

## v1.2.0-beta.3

- Integrate the dashboard title and navigation in a single header with one compass and a smaller wordmark.
- Add themed minimise, maximise, restore and close controls. Keep the dashboard's Windows resize and caption hit targets, system menu and existing close preference.
- Keep the Sensor Wall header separate without switching the dashboard window style.

## v1.2.0-beta.2

- Align the chart legend with its controls and group Sensor Wall with Reset chart and Pause. Refine dropdown corners.
- Skip redundant overlay redraws and repeated dock screen lookups. Release hidden dashboard artwork and unused companion sheets.
- Cache the configured GPU power limit for ten seconds. Keep live power readings on the monitoring interval.
- Include an optional offline frame-time comparison script for paired gameplay CSV exports.

## v1.2.0-beta.1

- Load saved folder comparisons on the first Storage visit. Daily checks read only the latest valid snapshot when needed.
- Add completed scans to the open history without rereading every previous snapshot.
- Reuse the game catalogue and skip redundant Connection refreshes when the running game list stays the same.
- Keep background session samples out of the Overview chart when the dashboard and overlay are hidden.

## v1.1.0-rc.30

- Refine Storage tile selection and clarify table headings and selected rows in Modern and OLED Black.
- Match Connection charts to Overview, mark the newest readings and distinguish pending readings from missed replies.
- Show battery bars in all four styles and separate device controls from the readings on both standard and wide layouts.
- Add labelled vector icons to the Settings sidebar and separate navigation from Save and Cancel.

## v1.1.0-rc.29

- Rename Modern Metro to Harekaze Modern. Existing style and accent selections carry over.
- Group processor and graphics readings, simplify the secondary metrics and highlight the latest chart samples in Modern and OLED Black.
- Add vector navigation icons, more compact button corners and a charcoal Modern palette. Keep OLED charts black.
- Reduce reflections and flowers on secondary readings, refine shortcut arrows and give the Japanese Overlay label more space.

## v1.1.0-rc.28

- Match dropdown rows to the popup width across all four themes. Hover highlights have equal side margins and the whole row responds to clicks.

## v1.1.0-rc.27

- Use themed dropdowns for Activity filters and Game Sessions history.
- Give horizontal and vertical Aero docks a glass gradient and glossy selection.
- Check hover entry and exit every 40 ms with no extra dismissal delay. Keep the edge gap active.

## v1.1.0-rc.26

- Buffer dashboard painting and discard stale pixels on frame changes and resize.
- Refresh the header on activation and redraw the dashboard after leaving Sensor Wall.

## v1.1.0-rc.25

- Hide the title bar in windowed Sensor Wall. Drag its header to move it and use the edges to resize.
- Shrink the Sensor Wall controls and remove the blossom decorations from both buttons.
- Align the Overlay switch, label and location arrow and centre the popup under the arrow.
- Lock manual table resizing and match header and row edges while keeping automatic window scaling.

## v1.1.0-rc.24

- Choose a ping destination in Connection. Save an IPv4 address or use one of three presets.
- Keep samples for different destinations separate and show the address on history row hover.
- Clip native grid scrollbars, centre the themed thumb and tighten Overlay spacing.
- Redraw Sensor Wall navigation, fullscreen and restore controls for each appearance.

## v1.1.0-rc.23

- Remove manual GPU comparisons, frame tests and route tests. Activity keeps automatic session data and GPU energy estimates.
- Compare router and internet readings in Connection without adding probes.
- Remove WLmouse screen capture and manual entry. Keep direct Beast X readings and saved history.
- Match scrollbars to each theme and give Aero Glass its own navigation and overlay controls.

## v1.1.0-rc.22

- Add Japanese and expand Simplified Chinese across the dashboard, settings, tools and confirmation dialogs.
- Use the saved language or Windows display language for installation, updates and removal.
- Test switching both languages back to English and validate translated placeholders.
- Include Harekaze.ico in source packages and rebuild from the extracted ZIP during release checks.

## v1.1.0-rc.21

- Add Simplified Chinese (Beta) under Settings > General. English stays the default.
- Translate navigation, dashboard views, settings, dock actions, Sensor Wall labels and common tool controls. Keep saved device names, keyboard bindings and file paths unchanged.
- Check switching back to English, language backup and recovery, and render all four tabs and seven settings pages in Chinese.

## v1.1.0-rc.20

- Let the Sakura Light mascot show through the selected device row while keeping the text and selection marker solid.
- Add optional OLED pixel shift for the overlay and battery strip in Settings > Overlay. Saved positions stay unchanged.

## v1.1.0-rc.19

- Keep the Sakura Light mascot in the same position across Overview, Storage, Connection and Devices.
- Soften the artwork behind data and keep selected rows opaque.

## v1.1.0-rc.18

- Choose different readings for the one-row Compact and two-row Standard layouts in Settings > Overlay. Poll only the readings needed by active views, recordings and sessions.
- Edit dock, overlay, corner, Sensor Wall and drag shortcuts under Settings > About.
- Improve selected device text, match the chart legends and remove arrows over Sakura flowers.
- Prepare Simplified Chinese strings for navigation, overlay settings and shortcuts. English remains active.

## v1.1.0-rc.17

- Give each style four named accents and preserve the saved colour slot.
- Show swatches and a check mark when previewing a different style. Check contrast for all 16 combinations.
- Skip CPU, memory, fan, clock and power limit queries when only the game session log needs readings.

## v1.1.0-rc.16

- Repaint checkbox backgrounds before drawing the check and label to prevent fragments of other controls appearing in Settings.
- Exercise all seven Settings pages through the navigation buttons in Aero Glass and check for leftover pixels across the four themes.

## v1.1.0-rc.15

- Share hover feedback across tabs, buttons, overlay controls, overview cards, Sensor Wall and dock icons in all four themes.
- Use a translucent compass for the app, installer, title bar, taskbar and tray, with ten icon sizes.
- Check that hover feedback clears on pointer exit and disabled buttons stay unchanged.

## v1.1.0-rc.14

- Fit Connection and Devices to the window when opening a tab or resizing.
- On wide windows, place readings beside the connection chart and device tools beside the table.
- Test layout changes with Troubleshooting open and after resizing on another tab.

## v1.1.0-rc.13

- Fit Connection and Devices to the current window, including when opening Devices after resizing.
- Use a single rounded edge for Sakura previews and overlays. Rosewood replaces Coral in Sakura Light, with pink secondary readings.
- Match checkbox text and check marks to the selected theme.
- Paint Overview before starting sensor sampling. Defer XML readers, session history and the Network Tests window.

## v1.1.0-rc.12

- Show the overlay and battery strip together on a contrasting preview canvas in all four styles.
- Open Sensor Wall inside the current window and provide separate icons for returning and toggling fullscreen.
- Keep direct fullscreen display selection on right-click. Esc returns one step at a time.

## v1.1.0-rc.11

- Fix overlapping labels blocking Reset style and Copy version in Settings.
- Extend Aero Glass and Sakura Light to Sensor Wall, selectors, input frames, menus and charts.
- Use pink as the Sakura Light secondary colour for all four accents. Add blossom details where space permits.
- Cache Sensor Wall tile backgrounds and check all eight Aero and Sakura colour combinations.

## v1.1.0-rc.10

- Open Sensor Wall from Overview or press F11. Right-click the button to select a monitor.
- View CPU and GPU history, logical processor activity, 16 sensor tiles and compact trends in landscape or portrait.
- Press Esc or F11 or click the red corner to return to the dashboard.

## v1.1.0-rc.9

- Move the version and keyboard shortcuts to Settings > About. Add Copy version.
- Give the chart more space and remove routine refresh labels from Overview and the gaming overlay.
- Simplify settings and device controls, shorten tool hints and match the connection legend to the graph.

## v1.1.0-rc.8

- Export saved preferences and dock shortcuts from Settings > Backup.
- Restore a trusted backup on next launch, with cancellation, checksum verification and a local recovery copy.
- Recover from an interrupted restore and handle missing settings folders on new installations.

## v1.1.0-rc.7

- Add Chibi - Full Body to Settings > Dock with three sizes and a still option. Existing selections are preserved.
- The seated companion swings her legs, blinks, waves, reacts to dragging and naps after five minutes of inactivity.
- Use existing pinned battery and GPU temperature readings for worried and overheated poses.

## v1.1.0-rc.6

- Draw the chibi directly on the desktop with transparent edges and no circular frame. Keep the compass badge and existing hover behaviour.
- Check transparency at all three companion sizes.

## v1.1.0-rc.5

- Choose Automatic, Harekaze or Chibi under Settings > Floating dock. Automatic uses Chibi in Sakura Light and the compass elsewhere.
- Choose a small, medium or large companion and switch expressions off for a still portrait.
- Reactions use existing readings for low pinned batteries and GPU temperatures of 85 °C or higher. The companion also reacts to dragging, dock collapse and five minutes of inactivity.

## v1.1.0-rc.4

- Paint the Sakura Light illustration behind Overview with a soft fade.
- Restore full-width charts, cards and summary buttons. Check that switching themes preserves their positions.

## v1.1.0-rc.3

- Add an illustrated portrait beside the Sakura Light Overview, embedded for offline use.
- Reserve space for the readings and chart when resizing. Other pages and themes retain their full width.
- Test portrait spacing at minimum and wide window sizes.

## v1.1.0-rc.2

- Use grayscale antialiasing and semibold text for small interface labels, tabs and summary cards.
- Increase contrast for secondary text in all four themes and shorten the Connection status line.
- Preserve the numeric editors and switch geometry.

## v1.1.0-rc.1

- Centre the Overlay switch thumb using the actual control dimensions. Test both positions from 100% through 250% scaling.
- Stop unused sensor timer wake-ups while hidden or minimised and release the unused Aero chart cache. Keep monitoring during active games, overlays and energy recordings.
- Reposition the dock and gaming overlay on display changes. Retain the preferred overlay screen when it is temporarily disconnected.
- Fall back to the previous valid display settings after a damaged save. Added legacy settings, recovery and placement tests.

## v1.1.0-beta.17

- Separated the Overlay label from the clickable switch and corrected mixer label overlap.
- Added rounded, theme-aware number fields with custom arrows and native editing.
- Added preview-only outlines for both Modern Metro overlays.

## v1.1.0-beta.16

- Separated navigation tabs, the overlay switch, placement arrow and Menu. Moved chart controls and storage actions into their own pages.
- Added an on-demand Sound mixer on the Dock and Menu with device selection, volume and mute controls for output, microphone and playback sessions.
- The Windows Sound shortcut remains available inside the mixer.

## v1.1.0-beta.15

- Removed the duplicate Dock settings entry from the main and tray menu. Settings > Dock and dock right-click controls remain.
- Appearance previews the gaming overlay and battery strip together without an extra background rectangle.
- Applied Aero Glass to both desktop overlays and smoothed Sakura Light text.

## v1.1.0-beta.14

- Organised Settings into General, Appearance, Monitoring, Gaming overlay and Dock.
- Added shared connection, storage and dock controls while keeping existing shortcuts and saved custom positions.
- Reset style changes only the appearance and accent.

## v1.1.0-beta.13

- Blend rounded dropdown corners into Aero Glass and Sakura Light panels.
- Match the When closing dropdown to the Appearance picker.

## v1.1.0-beta.12

- Network tests opens in a separate window and leaves the current dashboard page intact.
- Choose Modern Metro, OLED Black, Aero Glass or Sakura Light from one appearance selector. Existing settings and accents are preserved.

## v1.1.0-beta.11

- Overview now links to free space, connection readings and live batteries. Activity moved to Menu alongside Game sessions.
- Check fixed C and D drive capacity every five minutes. Warn below 10% or 10 GiB free.
- Scheduled folder snapshots defer during detected games. Turn off Daily folder scan in Storage.
- Highlight the largest measured increase of at least 1 GiB against the chosen baseline.

## v1.1.0-beta.10

- Added Connection health with automatic gateway and public latency checks, jitter, timeout rate, adapter throughput and 20 recent local windows.
- By default, ping 1.1.1.1 and the available router during listed games and when Connection is open. Select Always or Off on the tab.
- Added a direct Activity shortcut. Manual network tests, GPU efficiency and frame testing are under Advanced tools. Manual battery entry and WLmouse screen reading are under Devices > Troubleshooting.

## v1.1.0-beta.9

- In Companion mode, dragging the handle or Shift-dragging a tile collapses the dock into a circle under the pointer.
- Hold Shift when approaching the circle to prevent hover expansion. After dropping, move away and back to expand or click immediately.
- Keep the circle inside the working area and preserve vertical expansion at the sides.

## v1.1.0-beta.8

- Snap the dock to either side of the screen for vertical tiles. Drag away to restore the horizontal layout. Side placement persists across restarts.
- Choose whether closing the dashboard minimises to tray or exits. Remember the choice or reset it in Settings.
- Explicit Exit retains recording protection.

## v1.1.0-beta.7

- List pinned peripherals immediately and display saved percentages separately from live readings.
- Read receivers independently. Limit the wait for a device to 3.5 seconds and avoid duplicate requests while an earlier call is blocked.
- Preserve responsive devices during timeouts and add a stalled-receiver regression test.

## v1.1.0-beta.6

- Refined the Light dock with antialiased regular-weight labels, lighter icon strokes and a pastel background.
- Softened hover highlights and kept the icons aligned while hovering. Other dock themes retain their existing rendering.

## v1.1.0-beta.5

- Retry a missed Harpe Ace Mini read once on the known Omni channel.
- Queue one manual refresh when a scan is already busy. Show scan status and completion time.
- Preserve the live sample time across redraws and display receiver errors alongside saved Harpe percentages.

## v1.1.0-beta.4

- Edge hover now responds across the full hidden dock, including custom placements.
- Companion hover extends beyond the circle by 12 display-scaled pixels.
- Removed the deliberate hover wait. Check for movement every 40 ms while waiting to open and skip stationary pointers.

## v1.1.0-beta.3

- Fixed a first-use error when switching from Edge hover to Always floating before the dock had appeared.
- Added a regression test that clicks Always floating on a fresh, hidden dock and verifies it opens.

## v1.1.0-beta.2

- Smooth transparent dock corners and a draggable handle.
- Choose Edge hover, Always floating or Companion circle from Menu > Dock settings. Drag the circle or bar freely or reset to top or bottom centre.
- Ctrl + Alt + F9 suspends and resumes the whole dock. Game detection respects manual suspension.
- Preserves existing shortcuts and saves the selected mode and position.

## v1.1.0-beta.1

- Enable the optional floating dock from the dashboard or tray menu.
- Hover at the top centre of a display or use Ctrl + Alt + F9.
- Launch Hardware, Batteries, Overlay, Explorer and Sound, or add local files, apps, folders and websites. Drag to arrange up to 12 tiles.
- The dock pauses during detected games without requiring session logging.

## v1.0.0-rc.3

- Menu > Diagnostics shows local reports for the latest ten runs. Copy a report manually for troubleshooting.
- Record normal exits, tray transitions, managed exceptions, UI timer gaps and Windows taskbar recreation notices.
- Flag missing exit records on the next launch. No automatic uploads.

## v1.0.0-rc.2

- Light theme with pastel blossoms, dark text and four accent options across Harekaze.
- Per-user Windows setup adds a Start menu shortcut. Run setup again to update or remove. Portable use is still available.
- Optional launch to the tray at sign-in. Idle tray mode skips unnecessary sensor reads.
- Added checks for installer updates, removal and visible hardware readings.

## v1.0.0-rc.1

- Fixed square corners behind rounded controls and removed the blue surround from the Aero preview.
- Cyan, Lilac, Mint and Coral each have coordinated backgrounds, panels and accents. Classic and OLED keep their original colours.
- Preview responds to overlay opacity. Test mode checks all four themes and records dashboard redraw times.
- Portable Windows prerelease. Exit the previous copy from the tray before running Harekaze.exe.

## v0.9.15

- Added glass panels in Settings, glossy Analytics bars and themed frame charts.
- Matched secondary window headers, tables and dropdowns to the active theme.
- Tested switching Analytics from Aero to OLED while open.

## v0.9.14

- Optional Aero Glass now covers Storage tiles, Network metrics and latency plot, plus table headers and selections on all three data tabs.
- Live peripheral percentages gain battery meters, with amber for low readings. Saved readings stay labelled.
- Enable Menu > Settings > Aero Glass and save. No changes to the overlay or taskbar rendering.

## v0.9.13

- Opt in to Aero Glass under Menu > Settings. Try lilac or choose another accent.
- Hardware dashboard reflections, glossy meters, a softly lit graph and shared button styling. Cached effects simulate glass without live background blur.
- Existing preferences carry over. Close older versions from the tray before starting the unsigned Windows x64 build.

## v0.9.12

- Read the WLmouse Beast X 4K wireless receiver (36A7:A887) directly, including checksum verification. No WLmouse app or USB capture software required.
- In Peripherals, refresh and look for Beast X live. Pin it to include the percentage in the existing named battery strip.
- Charging state remains unknown. Saved display readings are still available as a fallback.
- Exit earlier versions from the tray before opening the unsigned Windows x64 build.

## v0.9.11

- Render dark labels on coloured buttons with grayscale anti-aliasing.
- Align menu text and check marks vertically and anchor the main menu to the right edge of its button.
- Apply the active accent to table selections and refresh pinned stars after theme changes.
- Remove both label overlaps on Clear pins. Test its entire hit area and verify clearing persists.

## v0.9.10

- Restored the named taskbar battery strip and gap control from v0.9.8. Existing pins and aliases carry over.
- Kept automatic gaming overlay launch and manual overrides.

## v0.9.9

- Pinned readings now default to native Windows notification icons. Hover for the device name or click to open Peripherals. Windows may put icons under the overflow arrow.
- The optional named strip no longer forces itself to the front on every position check.
- Enable automatic overlay launch under Menu > Settings. Works independently of game session logging. Manual visibility overrides are respected.
- For predictable visibility, use windowed or borderless fullscreen. Exclusive fullscreen may hide desktop overlays.
- Exit prior versions from the tray before running the unsigned Windows x64 build.

## v0.9.8

- Label mouse 31D2 as ROG Harpe Ace Mini in Peripherals and Harpe Ace on the taskbar. Existing pins and custom names are preserved.

## v0.9.7

- Show Harpe Ace Mini for your Omni mouse channel 31D2 in Peripherals, battery alerts and the taskbar. Custom names still take priority.
- Allow more room for long taskbar labels without changing saved pins.

## v0.9.6

- Storage tiles and selected rows now follow the accent colour and OLED preference.
- Restyled Network and Storage selectors, Menu and overlay placement menus. Custom network labels and targets remain editable.
- Peripherals is now a main tab. Click the Taskbar star or press Space on a row to pin its battery reading. Pins persist after restart.
- The strip floats immediately left of the primary horizontal taskbar notification area. Adjust Tray gap if needed. No reserved taskbar space or Explorer modifications.
- Close earlier builds from the tray before opening the unsigned Windows x64 executable.

## v0.9.5

- Reuse the NVIDIA sensor connection between samples and retry after disconnects.
- Reduce idle redraws and unnecessary benchmark history reads.
- A second launch signals the running copy to restore its window.
- Keep one previous game history checkpoint and recover it with tracking paused when needed.
- Exit older versions from the tray before running the extracted, unsigned Windows x64 build.

## v0.9

- Open Menu > Settings to choose a navy or OLED-black background and four accent colours.
- Preview the standard or compact gaming overlay and adjust its opacity from 40% to 100%.
- Choose a 1, 2 or 3 second hardware sampling interval.
- Manage tray minimisation, automatic game tracking and battery monitoring on launch in one window. Existing tracking and tray preferences carry over.
- Extract the Windows x64 ZIP and run Harekaze.exe. This is an unsigned release.

## v0.8

- Open Menu > Analytics to explore existing local game sessions by game and by date. Switch between 7, 30 and 90 days.
- Hover over daily bars for playtime, temperature, GPU load, energy and average board power.
- Enter Australian cents per kWh for estimated GPU cost. Overlapping sessions are omitted from energy totals.
- Compare manual GPU efficiency profiles with Stock for the same scene and card. Existing session and benchmark files need no conversion.
- Extract the Windows x64 ZIP and run Harekaze.exe. This is an unsigned release.

## v0.7

- Enable local tracking in Menu > Game sessions. Add custom game executables under Game list.
- View playtime, session count, GPU load, peak temperature, average board power and estimated energy for seven days, thirty days or all time.
- Track sessions while minimised and reopen history from the tray. Interrupted sessions retain their last checkpoint.
- Measurements are board-wide. Playtime includes background and menu time. No FPS capture, injection or game modification is needed.
- Extract the Windows x64 ZIP and run Harekaze.exe. This is an unsigned build.

## v0.6.2

- Gently rounded controls, metric cards, storage tiles, chart panels and gaming overlay. Dark menus and native window styling where supported.
- Rename devices in Peripherals and see individual battery readings in the tray menu after starting monitoring.
- Hide unused Omni channels and choose a tray warning threshold. Zero turns warnings off.
- Existing ROG battery queries are unchanged. Beast X remains manual or display-assisted.

## v0.6.1

- Added model-specific battery queries for Azoth 1A83, Delta II 1AFA and separate Omni 1ACE keyboard and mouse channels.
- In Menu > Peripherals, wake devices and click Refresh. ROG live identifies a validated reply. Unpaired channels, sleeping devices and blocked reads can show no result.
- Tested with simulated replies. Hardware confirmation pending. Beast X continues to use the display reader or manual entry.

## v0.6

- Open **Menu > Peripherals** to review WLmouse and ASUS receiver presence, battery availability and recent readings. The same menu is available from the tray.
- Read standard HID battery values where available. Unreported percentages remain unknown. Receiver presence alone does not confirm that a wireless peripheral is awake.
- Add an optional WLmouse display reader and manual reference readings. Check display estimates against the vendor app. No device settings are changed.
- Add one-click publishing from the original Git checkout. Builds run locally before publishing.
- Unzip the Windows x64 package and run Harekaze.exe. This is an unsigned build.

## v0.5.1

- Fixed the Hardware button hit area and toolbar overlap at minimum width.
- Added a standalone battery diagnostic.

## v0.5

- Added GPU power sampling and profile comparisons.

## v0.4

- Added connection history, route comparisons and in-game latency input.

## v0.3.2

- Added DPI-aware rendering, tray support and an experimental frame benchmark.

## v0.3.1

- Added a floating, click-through hardware overlay.

## v0.3

- Added hardware monitoring.

## v0.2

- Added a storage map and history comparisons.

## v0.1

- Added the first storage scanner.
