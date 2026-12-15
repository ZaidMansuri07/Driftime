# Driftime

[![build](https://github.com/ZaidMansuri07/Driftime/actions/workflows/build.yml/badge.svg)](https://github.com/ZaidMansuri07/Driftime/actions/workflows/build.yml) [![release](https://img.shields.io/github/v/release/ZaidMansuri07/Driftime)](https://github.com/ZaidMansuri07/Driftime/releases/latest) [![license: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

A hand-drawn, marker-style analog clock **screensaver** for Windows. Twelve chunky numbers drift gently around a loose ring, with a fat hour hand and a thin sweeping second hand, on a dark stage. Pure black if you like.

- **Only runs when you're away.** After the idle time you choose (1-30 min) it fades in on every monitor. Nothing runs in the background the rest of the time (0 MB).
- **One tiny app:** a single ~52 KB `Driftime.exe`. No runtime to install, no service. The exe installs itself.
- **Fully customisable:** 8 presets plus your own saved presets, any installed font, number and needle sizes, widths, styles and colours, floating speed, background light (fixed, Windows accent colour, or time of day), date in a corner, optional soft tick, fade. Live preview.

![Presets](docs/presets.png)

## Screenshots

| Numbers tab | Needles tab | Extras tab |
|---|---|---|
| ![Numbers](docs/settings-numbers.png) | ![Needles](docs/settings-needles.png) | ![Extras](docs/settings-extras.png) |

## Install

Requirements: Windows 10/11, nothing else. No admin rights needed.

**Scoop** (once the release asset hash is filled in, see `bucket/driftime.json`):

```powershell
scoop install https://raw.githubusercontent.com/ZaidMansuri07/Driftime/main/bucket/driftime.json
```

**Download the exe:** get [Driftime.exe from the latest release](https://github.com/ZaidMansuri07/Driftime/releases/latest), then run

```powershell
.\Driftime.exe /install 5      # screensaver after 5 minutes idle (omit the number to keep your current wait time)
```

**Build it yourself** (uses the C# compiler that ships with Windows):

```powershell
.\scripts\build.ps1
.\scripts\install.ps1 -Minutes 5
```

The exe is unsigned, so SmartScreen may warn on a downloaded copy ([why, and the options](docs/SIGNING.md)). The release lists its SHA-256.

Afterwards, open **Driftime** from the Start menu only when you want to change something. Remove it with `Driftime.exe /uninstall` or `scripts\uninstall.ps1`.

## What it costs

| State | RAM | CPU |
|---|---|---|
| Normal use | **0 MB** (no process running) | none |
| Settings window open | ~40 MB | low |
| Screensaver running | ~41 MB | ~6% while on screen |

## Limits

- The lock / sign-in screen can't show a live clock: Windows only allows a still picture there. Driftime doesn't touch it.
- Driftime used to also redraw your wallpaper every minute (v1.0). That was removed in v1.1: a wallpaper can't move, so it looked dead.
- Windows only. Default font is **Ink Free** (ships with Windows); Segoe Print is the fallback.

## Documentation

- [Usage guide](docs/USAGE.md)
- [Settings reference](docs/SETTINGS.md)
- [How it works](docs/HOW-IT-WORKS.md), including what didn't work
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Code signing](docs/SIGNING.md)
- [Changelog](CHANGELOG.md)

## Project layout

```
src/Driftime.cs      the whole app (one file)
scripts/             build, install, uninstall, set-idle-minutes, sign
bucket/              Scoop manifest
packaging/winget/    winget manifest (prepared, not submitted)
docs/                documentation and screenshots
web/preview.html     early browser prototype (not used by the app)
```

## Licence

[MIT](LICENSE). The visual style is inspired by a clock seen in a live-performance video; no footage, artwork or other assets from it are used.