# Thermal Peek for Windows

A Windows 10/11 port of the Thermal Peek Plasma widget. It shows system temperatures as a circle
gauge, top bar, progress line, fire icon (levels 1–5), hardware icon or plain text, using the same
look, level logic, tags and settings as the KDE version.

Windows has no API for custom widgets inside the taskbar, so the Plasma panel is replaced by three
surfaces. Use any of them, or all three:

| Plasma | Windows |
| --- | --- |
| Panel widget | **Tray icons**, one per sensor, drawn live (number, circle, bar, fire or hardware icon) |
| Panel widget | **Floating bar**, a row or column of gauges you can drag anywhere, for example just above the taskbar |
| Desktop widget | **Desktop widget**, a resizable card under all windows with a **temperature graph** or a **gauge grid** |

Sensors come from [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor):
CPU (package, per core), GPU (NVIDIA, AMD, Intel), NVMe/SATA drives, motherboard (Super I/O),
DDR5 memory, PSU and battery.

## Features
- All 6 display modes of the Plasma widget, with the same glyphs and fire icons
- **Tags** (CPU, C1…, GPU, NVME1…, SSD1…, MB, RAM) suggested automatically, editable per sensor
- **Reorderable** sensors (Order page)
- **Level colours**: 4 thresholds give 5 levels, each with its own colour
- **Missing sensors are handled gracefully**: a sensor that disappears (dGPU switched off, drive
  unplugged) is hidden and comes back when it reappears, and it stays saved
- °C / °F, custom text colour, font size, gauge size, update rate, spacing, tag position
- Light / dark theme follows Windows
- Autostart at sign-in with administrator rights, without a UAC prompt (scheduled task)
- Single instance: starting it again opens the settings
- **Opt-in logging of dangerous temperatures** to the Windows event log, like the journal logging
  of the Plasma widget

## Install
Download `thermalpeek-*-windows-x64.zip` (or `-arm64`) from
[Releases](https://github.com/DeadlineDoggo/ThermalPeek/releases), unzip it anywhere and run
`ThermalPeek.exe`. It is self-contained: no .NET runtime needed.

## Requirements
- Windows 10 or 11, x64 or ARM64
- To build it: the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Administrator rights** for CPU, drive and motherboard sensors. Without them, mostly the GPU
  works. The app asks for elevation when it starts.
- **[PawnIO](https://pawnio.eu/)** driver for CPU and motherboard sensors. LibreHardwareMonitor uses
  it instead of the old WinRing0 driver (which Windows Defender blocks):
  ```powershell
  winget install namazso.PawnIO
  ```

## Build and run
From this folder (`windows/`):

```powershell
dotnet build -c Release ThermalPeek
.\ThermalPeek\bin\Release\net10.0-windows\ThermalPeek.exe
```

During development `dotnet run --project ThermalPeek -- --no-elevate` starts it without the UAC
prompt (limited sensors).

The release zips (self-contained single exe, x64 and ARM64), from the repository root in Git Bash:

```bash
sh packaging/build-windows.sh "$(jq -r .KPlugin.Version metadata.json)" dist
```

The version comes from `KPlugin.Version` in `metadata.json`, shared with the Plasma widget.

### Command line
| Option | Effect |
| --- | --- |
| `--no-elevate` | don't ask for administrator rights |
| `--elevated` | used internally after the UAC prompt |

## Usage
On the first start Thermal Peek picks one sensor for each CPU, GPU and drive and opens its
settings. Afterwards:

- **Tray icon:** double-click opens the settings, right-click shows the menu (settings, floating
  bar, desktop widget, exit).
- **Floating bar / desktop widget:** drag with the left mouse button, right-click for options
  (vertical, always on top, lock, graph or grid, hide…). Resize the desktop widget with the grip in
  its corner.

Settings pages:
- **Sensors:** tick the sensors to show, edit tags and icons. Values update live.
- **Order:** move sensors up and down. First is left in a horizontal bar, top in a vertical one.
- **Appearance:** display mode, tag, spacing, levels and their colours, icon mode, text.
- **Desktop:** desktop widget on or off, graph or grid, history length, columns.
- **Logging:** opt in to event log entries for dangerous temperatures (limit and repeat interval).
- **Windows:** tray icons and their style (tag as a separate icon before or after the value, fill
  direction of the hardware icon), floating bar, autostart.

### Keeping tray icons visible
New notification-area icons start hidden behind the `^` arrow. Turn them on in **Settings →
Personalization → Taskbar → Other system tray icons → ThermalPeek**, or drag them onto the taskbar.
Windows remembers this per icon, so Thermal Peek only re-creates its icons when the sensor list or
order changes.

### Picking sensors
| Want | Choose |
| --- | --- |
| Whole CPU | AMD: `Core (Tctl/Tdie)`; Intel: `CPU Package` (or `Core Max` for the hottest core) |
| GPU | `GPU Core` (`GPU Hot Spot` is the hottest spot of the die) |
| NVMe drive | `Composite Temperature` (`Temperature #2` and up are single sensors) |
| SATA SSD / HDD | `Temperature` of that drive |
| Motherboard / chipset | the Super I/O chip (e.g. `Nuvoton NCT6798D`): `System`, `Motherboard`, `PCH` |

Drives are listed by model name, so you don't have to map device names like on Linux.

## Logging dangerous temperatures
Enable it on the *Logging* page. While a sensor is at or above the limit (default 90 °C) Thermal
Peek writes a **Warning** at once, then again every repeat interval, and an **Information** entry
when it drops 2 °C below the limit. Entries are in **Event Viewer → Windows Logs → Application**,
source `ThermalPeek`, or in PowerShell:

```powershell
Get-WinEvent -FilterHashtable @{ LogName='Application'; ProviderName='ThermalPeek' }
```

The `ThermalPeek` event source is registered the first time Thermal Peek runs with administrator
rights (the default). Without them the entries go to `%APPDATA%\ThermalPeek\temperatures.log`.

## Settings file
`%APPDATA%\ThermalPeek\settings.json`. The keys are the same as in the Plasma widget's
`contents/config/main.xml` (camelCase), plus Windows-only options at the end. Delete the file to
start over.

## Project layout
```
ThermalPeek.csproj           .NET 10 WPF app (+ WinForms for the tray icon)
app.manifest                 per-monitor DPI, asInvoker (elevation is requested at start)
App.xaml(.cs)                start-up, single instance, elevation, wiring
Core/Settings.cs             settings (port of main.xml) and the JSON store
Core/SensorService.cs        LibreHardwareMonitor polling on a worker thread, history for the graph
Core/Tags.cs                 automatic tags and icons (port of Tags.js)
Core/SystemIntegration.cs    admin check, theme, autostart task
Core/TempLogger.cs           event log logging of hot sensors (port of TempLogger.qml)
Rendering/Shapes.cs          glyphs and fire icons (same SVG paths as contents/icons), arc and bar
Rendering/Look.cs            level / colour / text logic, fonts, theme colours
Controls/SensorItem.cs       one sensor: tag + gauge + value (port of SensorItem.qml)
Controls/TempChart.cs        history graph with legend (port of TempChart.qml)
Tray/                        tray icon drawing and the icons / menu
Views/BarWindow.cs           floating bar
Views/DesktopWindow.cs       desktop widget (graph / grid), kept under all windows
Views/SettingsWindow.xaml    settings pages
```

## Known limitations
- No widget inside the taskbar itself (Windows 11 has no API for it); tray icons and the floating
  bar are the closest equivalent.
- The desktop widget stays under all windows. On some Windows 11 builds **Win+D** may still hide
  it until you click the desktop.
- Some laptops' embedded controllers and some USB enclosures don't report temperatures at all.
