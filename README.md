<p align="center">
  <img src="docs/banner.svg" alt="Thermal Peek: live system temperatures for your KDE Plasma panel">
</p>

# Thermal Peek

[![CI](https://github.com/DeadlineDoggo/ThermalPeek/actions/workflows/ci.yml/badge.svg)](https://github.com/DeadlineDoggo/ThermalPeek/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/DeadlineDoggo/ThermalPeek?color=4c8&cacheSeconds=600)](https://github.com/DeadlineDoggo/ThermalPeek/releases)

A KDE Plasma 6 widget that shows system temperatures in your panel (or on the desktop) as a circle
gauge, top bar, progress line, fire icon (levels 1–5) or plain text.

Sensors come from KSysGuard, so anything it can read works: CPU, GPU, NVMe/SSD drives, ACPI and
other lm-sensors devices.

**Windows 10/11** gets a port with the same gauges, tags, levels and settings: tray icons, a
floating bar and a desktop widget, with sensors from LibreHardwareMonitor. See
[`windows/README.md`](windows/README.md).

## Features
- **6 display modes:** circle gauge, top bar, progress line, fire icon, hardware icon, text only
- **Hardware icons:** CPU, GPU, NVMe, HDD, SSD, motherboard, bolt, unknown and point glyphs, picked
  automatically per sensor (or manually). Set the icon colour, the fill colour (fixed or by level)
  and whether the icon fills bottom-to-top or left-to-right like a progress bar
- **Any temperature sensor** from KSysGuard, including CPU average/min/max, per-core, GPU and drives
- **Tags** (CPU, GPU, NVME1…) with automatic suggestions, editable per sensor, shown above, below,
  left or right of the gauge
- **Reorderable** sensors on a dedicated *Order* page
- **Level colours:** 4 thresholds split temperatures into 5 levels, each with its own colour
- **Adjustable spacing** between sensors and between tag and gauge
- Optional temperature value (hide it under the fire icon, for example), °C / °F, custom text
  colour, font size, gauge size and update rate
- **Missing sensors are handled gracefully.** If a sensor disappears (for example the dGPU is
  switched off with envycontrol or a MUX switch), it is hidden on the panel but stays saved, and
  it shows up again when it comes back
- **Separate desktop view:** on the desktop the widget is freely resizable and shows either a
  **temperature graph** (history of all sensors with a legend, configurable length) or a
  **zoomed-in gauge grid** (adjustable columns, gauges scale with the widget). In a panel it always
  shows the compact gauges
- **Opt-in journal logging:** sensors at or above a limit (default 90 °C) are written to the system
  journal immediately, then repeatedly while hot, and once when back to normal
  (`journalctl -t thermalpeek`)
- In a panel the gauge scales to the panel thickness

## Requirements
- KDE Plasma 6 (developed and tested on 6.7.5)
- KSysGuard sensors (`ksystemstats`, `libksysguard`). Drive and board sensors need `lm_sensors`
  data. NVIDIA GPU temperature needs `nvidia-utils`.

## Install
Download from [Releases](https://github.com/DeadlineDoggo/ThermalPeek/releases):

| System | Install |
| --- | --- |
| any Plasma 6 desktop | `kpackagetool6 -t Plasma/Applet -i thermalpeek-*.plasmoid` (`-u` to update), or *Add Widgets → Get New Widgets → Install Widget From Local File* |
| Debian, Ubuntu | `sudo apt install ./thermalpeek_*.deb` |
| Fedora, openSUSE | `sudo dnf install ./thermalpeek-*.rpm` |
| Arch Linux | `sudo pacman -U thermalpeek-*.pkg.tar.zst` |
| Windows 10/11 | unzip `thermalpeek-*-windows-x64.zip` (or `-arm64`) and run `ThermalPeek.exe` |

The packages install the widget for all users together with its icon. Releases `vX.Y.0` are full
releases, the others are nightly pre-releases.

### From source
From the project directory:

```bash
kpackagetool6 -t Plasma/Applet -i .
```

Update after pulling changes or editing files:

```bash
kpackagetool6 -t Plasma/Applet -u .
```

Remove:

```bash
kpackagetool6 -t Plasma/Applet -r org.kde.thermalpeek
```

Install the widget icon (shown in *Add Widgets* and the widget settings) once:

```bash
install -Dm644 docs/logo.svg \
  ~/.local/share/icons/hicolor/scalable/apps/org.kde.thermalpeek.svg
```

Reload the shell so changes show up:

```bash
systemctl --user restart plasma-plasmashell.service
# or: kquitapp6 plasmashell && kstart plasmashell
```

## Usage
1. Right-click the panel → **Add Widgets…** → search **Thermal Peek** → drag it into the panel.
2. Right-click the widget → **Configure Thermal Peek…**
3. Configure it on these pages:
   - **Sensors:** tick the temperature sensors to show and edit their tags.
   - **Order:** move sensors up or down. First is left (horizontal panel) or top (vertical panel).
   - **Desktop:** graph or grid view, graph history length, grid columns.
   - **Logging:** opt in to journal entries for dangerous temperatures (limit and repeat interval).
   - **Appearance:** display mode, tag position, spacing, colours, thresholds and range.
4. Right-click the widget → **Quit** (red, *Ukončiť* in Slovak) removes it from the panel. Plasma
   offers **Undo** in the notification that follows.

Changes made on the *Sensors* page need **Apply** before they appear on the *Order* page.

Hover the widget to see the full sensor names.

### Picking sensors
| Want | Choose |
| --- | --- |
| Whole CPU | `cpu/all/maximumTemperature` (hottest core) or `averageTemperature` |
| NVMe drive | the **Composite** entry of `nvme-pci-…`. Sensor 1 and 2 are individual chips. |
| SATA SSD / HDD | `drivetemp-scsi-…` (needs the `drivetemp` module, see below) |
| GPU | `gpu/gpuN/temperature` |
| Motherboard / chipset | `acpitz-acpi-0` |

### Which sensor is which drive?
- **NVMe** drives appear as `nvme-pci-XXXX` (`e100` is PCI `e1:00.0`). List them with:
  ```bash
  for n in /sys/class/nvme/nvme*; do echo "$(basename $n)  $(cat $n/model)  $(basename $(readlink -f $n/device))"; done
  ```
- **SATA SSDs and HDDs** (also many USB/SCSI drives) appear as `drivetemp-scsi-H:C:T:L` once the
  kernel `drivetemp` module is loaded. It is not always loaded by default:
  ```bash
  sudo modprobe drivetemp                                  # load now
  echo drivetemp | sudo tee /etc/modules-load.d/drivetemp.conf   # load on every boot
  lsblk -d -o NAME,MODEL,SIZE,TRAN,HCTL                    # HCTL = H:C:T:L of the sensor name
  ```
  Some drives, USB enclosures and RAID controllers don't report a temperature at all. Then no
  sensor exists for them and the drive can't be shown (`smartctl -A /dev/sdX` may still work, see
  the roadmap).
- Run `sensors` to see everything lm-sensors knows about.

## Configuration notes
- **Level thresholds:** default `45,60,75,90` °C give levels 1–5. Each level has a colour, and the
  fire icon uses the matching `fire-N.svg`.
- **Bar range:** the temperature at which a bar or circle is empty and full.
- **Update rate:** how often values refresh, in seconds.

## Journal logging
Enable it on the *Logging* page. While a sensor is at or above the limit it logs a warning at once,
then again every repeat interval, and a notice when it drops 2 °C below the limit:

```bash
journalctl -t thermalpeek            # all entries
journalctl -t thermalpeek -p warning -f   # follow only alerts
```

It runs `logger` (util-linux) and only works while the widget is loaded.

## Development
Test without installing (needs `plasma-sdk`):

```bash
plasmoidviewer -a . -l topedge     # or: -f horizontal
```

Project layout:

```
metadata.json                  plugin id: org.kde.thermalpeek
contents/config/main.xml       settings schema
contents/config/config.qml     config page list (Sensors, Order, Desktop, Appearance)
contents/ui/main.qml           layout of all sensors, panel handling
contents/ui/DesktopView.qml    desktop card: graph or gauge grid
contents/ui/TempChart.qml      history graph with legend
contents/ui/SensorItem.qml     one sensor: level logic, tag and chosen gauge
contents/ui/TempLabel.qml      temperature text
contents/ui/TempLogger.qml     journal logging of one sensor above the limit
contents/ui/Tags.js            automatic tag suggestions
contents/ui/gauges/            CircleGauge, BarGauge, FireIcon
contents/ui/config/            Sensors, Order, Desktop and Appearance pages
contents/icons/glyphs/         hardware glyphs for the icon mode (single-colour masks)
contents/icons/                fire-1..5.svg (fire levels), order.svg (config page icon)
docs/logo.svg                  project logo, also the widget icon
docs/banner.svg                README banner (banner.png is generated, git-ignored)
packaging/                     .plasmoid and .deb/.rpm/Arch packages (nfpm), Windows zips
windows/                       Windows port (WPF / .NET 10), see windows/README.md
.github/                       CI, release workflow, release notes script
```

### Releasing
The version is `KPlugin.Version` in `metadata.json`; the release tag must match it. The Windows
app reads its version from there too.

```bash
# edit metadata.json -> "Version": "1.1.0"
git commit -am "chore: release v1.1.0"
git push origin main                       # wait for green CI
git tag v1.1.0 && git push origin v1.1.0   # vX.Y.0: draft release, vX.Y.Z: nightly pre-release
```

Preview the notes: `sh .github/scripts/release-notes.sh v1.1.0 "" HEAD`.

## Roadmap
- C++ QML plugin reading `/sys/class/hwmon`, `thermal_zone*`, NVML and `smartctl` (drives without
  a kernel sensor) for sources
  KSysGuard doesn't expose
- Per-sensor display mode and name

## License
MIT (see `metadata.json`). Add a `LICENSE` file before publishing.
