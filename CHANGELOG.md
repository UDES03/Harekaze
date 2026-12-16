# Harekaze release notes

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
