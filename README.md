# Driftime

[![build](https://github.com/ZaidMansuri07/Driftime/actions/workflows/build.yml/badge.svg)](https://github.com/ZaidMansuri07/Driftime/actions/workflows/build.yml) [![release](https://img.shields.io/github/v/release/ZaidMansuri07/Driftime)](https://github.com/ZaidMansuri07/Driftime/releases/latest) [![license: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

A hand-drawn, marker-style analog clock for Windows. Twelve chunky numbers drift gently around a loose ring, with a fat hour hand and a thin sweeping second hand, on a dark stage. Pure black if you like.

- **While you work:** your wallpaper shows the clock, refreshed once a minute. Nothing stays running (0 MB).
- **When you're away:** after 5 minutes idle (configurable) it becomes a live screensaver with floating numbers and a smooth second hand.
- **One tiny app:** a single 34 KB `Driftime.exe`. No installer, no runtime to install, no background service.
- **Fully customisable:** 8 presets, any installed font, number/needle sizes, widths, styles and colours, floating speed, background glow, clock width and height. Live preview.

![Presets](docs/presets.png)

## Screenshots

| Settings: live preview, presets, tabs | Settings: needle styles |
|---|---|
| ![Settings window, Numbers tab](docs/settings-numbers.png) | ![Settings window, Needles tab](docs/settings-needles.png) |

The wallpaper in **Pure Black** (refreshed once a minute; the screensaver adds seconds and floating numbers):

![Pure Black wallpaper](docs/wallpaper-pure-black.png)

## Quick start

Requirements: Windows 10/11, nothing else.

**Option A - download the exe** (fastest): get **[Driftime.exe from the latest release](https://github.com/ZaidMansuri07/Driftime/releases/latest)** (the exe is on the Releases page, not in the file list above), download or clone this repo for the scripts, then:

```powershell
.\scripts\install.ps1 -Exe "$HOME\Downloads\Driftime.exe"
```

**Option B - build it yourself** (uses the C# compiler that ships with Windows, nothing to install):

```powershell
.\scripts\build.ps1      # builds dist\Driftime.exe
.\scripts\install.ps1    # installs for the current user (no admin needed)
```

The exe is unsigned, so Windows SmartScreen may warn on Option A. Option B avoids that. The release page lists the file's SHA-256 so you can check it.

That's it. Afterwards you only open **Driftime** from the Start menu when you want to change something.

| What | Details |
|---|---|
| Screensaver | Starts after 5 min idle. Change with `scripts\set-idle-minutes.ps1 10` |
| Wallpaper | Redrawn every minute by a scheduled task ("Driftime Wallpaper") |
| Settings | Start menu → **Driftime** (live preview, presets, Save) |
| Remove | `.\scripts\uninstall.ps1` (restores your previous wallpaper) |

## What it costs

| State | RAM | CPU |
|---|---|---|
| Normal use (wallpaper only) | **0 MB** (no process running) | ~1 s of CPU per minute |
| Wallpaper refresh (1 s each minute) | ~30 MB, then freed | tiny |
| Settings window open | ~40 MB | low |
| Screensaver running | ~41 MB | ~6% while on screen |

## Limits (please read)

- **The lock / sign-in screen cannot show a live clock.** Windows only allows a still picture there. Driftime does not touch it. You can set the wallpaper image (`%USERPROFILE%\Driftime\wallA.png`) as your lock screen picture by hand if you want a still version.
- The wallpaper updates **once a minute**; seconds and floating numbers are screensaver-only.
- Primary monitor only. Windows only.
- Uses the Windows font **Ink Free** by default (ships with Windows, not bundled here). If it's missing, "Segoe Print" is used.

## Documentation

- [Usage guide](docs/USAGE.md) – install, change settings, idle time, uninstall
- [Settings reference](docs/SETTINGS.md) – every option explained
- [How it works](docs/HOW-IT-WORKS.md) – design, files, and what didn't work (and why)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Changelog](CHANGELOG.md)

## Project layout

```
Driftime/
  src/Driftime.cs        the whole app (one file)
  scripts/               build, install, uninstall, set-idle-minutes
  dist/Driftime.exe      build output
  docs/                  documentation
  web/preview.html       early browser prototype of the clock (optional, not used by the app)
  LICENSE  CHANGELOG.md
```

## Licence

[MIT](LICENSE). The visual style is inspired by a clock seen in a live-performance video; no footage, artwork or other assets from it are used.
