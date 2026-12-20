# Harekaze | 晴風

A native Windows dashboard for PC sensors, connection quality, storage and wireless peripheral batteries. Keep an eye on your GPU while playing, compare internet latency with your router, or pin a headset battery percentage beside the system tray.

[Download for Windows x64](https://github.com/UDES03/Harekaze/releases) | [User guide](GUIDE.md) | [Release notes](CHANGELOG.md)

![Harekaze Modern overview with CPU and GPU utilisation history, temperatures, memory and power](docs/screenshots/hardware.png)

## Getting started

Choose one file from the [release assets](https://github.com/UDES03/Harekaze/releases). Beta and RC builds are prereleases. Windows builds are unsigned.

| Download | How to use it |
| --- | --- |
| `*-win-x64-setup.exe` | Run to install for your Windows account. Run setup again to update or remove Harekaze. |
| `*-win-x64-portable.zip` | Extract the folder and run `Harekaze.exe`. Settings and history still use your Windows profile. |
| `SHA256SUMS.txt` | Compare the file hash with the output of `Get-FileHash` in PowerShell. |

Exit Harekaze from the tray before updating. Settings and history are preserved.

## On the desktop and in games

**Overview** shows hardware readings and recent utilisation. Open Sensor Wall for a larger display, or switch on Overlay and pick the readings and shortcuts under Settings. Use windowed or borderless mode for games. Exclusive fullscreen can hide the overlay.

**Storage** tracks folder sizes across scans. Select a folder to open it in Explorer. **Connection** plots router and internet replies together so you can see where latency spikes begin. **Devices** shows battery levels for supported receivers and lets you pin readings to the taskbar. Available sensors and battery readings depend on hardware.

## Sensor Wall in 1.3 Beta

Press F11 for a live dashboard. The sliders button lets you choose a layout, hide sensor groups or enable pixel shift and idle dimming. The example below uses sample readings.

![Sensor Wall with CPU and GPU dials, history, latency and disk activity](docs/screenshots/sensor-wall.png)

## Appearance

Choose Harekaze Modern, Aero Glass, Sakura Light or OLED Black under Settings > Appearance. These screenshots come from the app's test run and include sample data.

| Connection in Aero Glass | Devices in Sakura Light |
| --- | --- |
| ![Router and internet ping history](docs/screenshots/connection-glass.png) | ![Battery levels and taskbar pins](docs/screenshots/light-peripherals.png) |

<details>
<summary>OLED Black with overlay and battery strip previews</summary>

![Appearance settings in OLED Black](docs/screenshots/oled-settings-1.png)

</details>

## Languages and diagnostics

English and Simplified Chinese are included. To contribute a language, copy [Harekaze-Translations.csv](Harekaze-Translations.csv) and fill in the Translation column. See the [translation guide](GUIDE.md#community-translations) for formatting.

Diagnostics stay local. If you report a problem, include the version, Windows display scaling and steps to reproduce it. Review any copied diagnostic text before sharing.

## Build and test

Use Windows x64 with Windows PowerShell and the .NET Framework 4.x compiler. From the repository root run the following commands.

```powershell
.\build.ps1
Start-Process .\Harekaze.exe -ArgumentList '--test' -Wait
Get-Content .\test-report.txt
```

The test suite generates screenshots under `test-data`. To verify a release from a clean tagged master checkout, run `.\Publish.ps1 -DryRun`. It tests the installer, extracts and verifies the portable archive, and rebuilds from the tagged source. Only maintainers should run `Publish.cmd` to publish to the public UDES03/Harekaze repository. The publisher verifies the repository ID, visibility and push permission.