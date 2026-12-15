# Driftime

[![build](https://github.com/ZaidMansuri07/Driftime/actions/workflows/build.yml/badge.svg)](https://github.com/ZaidMansuri07/Driftime/actions/workflows/build.yml) [![release](https://img.shields.io/github/v/release/ZaidMansuri07/Driftime)](https://github.com/ZaidMansuri07/Driftime/releases/latest) [![license: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

A hand-drawn, marker-style analog clock **screensaver** for Windows, plus an optional **lyrics view and floating widget** for whatever song is playing. Use any part on its own, or all of them.

- **Clock screensaver:** twelve chunky numbers drift around a loose ring, with a fat hour hand and a thin sweeping second hand. Pure black if you like.
- **Lyrics screensaver:** when a song is playing (Spotify or any player), the screensaver shows its time-synced lyrics, cover, writers and credits, themed by the song: cover colours plus falling petals, rain, stars, embers or snow picked from the title and lyrics.
- **Floating widget:** a small always-on-top card with the cover, song and current line. Drag it anywhere. It works without the screensaver.
- **Everything is switchable and free:** each part (clock, lyrics, widget, cover, credits, motif, colours) can be turned on, off or restyled. No account, no keys, no payment.
- **Only runs when you're away** (screensaver). After the idle time you choose (1-30 min) it fades in on every monitor. Nothing runs in the background the rest of the time (0 MB).
- **One tiny app:** a single ~100 KB `Driftime.exe`. No runtime to install, no service. The exe installs itself.
- **Fully customisable:** 8 presets plus your own saved presets, any installed font, number and needle sizes, widths, styles and colours, floating speed, background light (fixed, Windows accent colour, or time of day), date in a corner, optional soft tick, fade. Live preview.

![Presets](docs/presets.png)

![Lyrics view and widget (demo song)](docs/lyrics.png)

## Screenshots

| Numbers | Needles | Extras |
|---|---|---|
| ![Numbers](docs/settings-numbers.png) | ![Needles](docs/settings-needles.png) | ![Extras](docs/settings-extras.png) |

| Lyrics | Widget |
|---|---|
| ![Lyrics](docs/settings-lyrics.png) | ![Widget](docs/settings-widget.png) |

## Install

Windows 10/11, nothing else, no admin rights. Full guide: [docs/INSTALL.md](docs/INSTALL.md).

1. Get `Driftime.exe` from the [latest release](https://github.com/ZaidMansuri07/Driftime/releases/latest), or build it: `.\scripts\build.ps1`. (Scoop: `scoop install https://raw.githubusercontent.com/ZaidMansuri07/Driftime/main/bucket/driftime.json`.)
2. Install only what you want:

```powershell
.\Driftime.exe /install 5                    # screensaver (clock, and lyrics when music plays), after 5 min idle
.\Driftime.exe /install 5 /widget            # plus the floating widget, starting with Windows
.\Driftime.exe /install /widget /nosaver     # only the widget
```

The exe is unsigned, so SmartScreen may warn on a downloaded copy ([why, and the options](docs/SIGNING.md)); the release lists its SHA-256.

Afterwards open **Driftime** from the Start menu to change anything, including switching the screensaver or widget on and off. Remove it with `Driftime.exe /uninstall`.
## What it costs

| State | RAM | CPU |
|---|---|---|
| Normal use | **0 MB** (no process running) | none |
| Settings window open | ~40 MB | low |
| Screensaver running | ~41 MB | ~6% while on screen |
| Widget running (optional) | ~40-60 MB | low |

## Limits

- The lock / sign-in screen can't show a live clock: Windows only allows a still picture there. Driftime doesn't touch it.
- Driftime used to also redraw your wallpaper every minute (v1.0). That was removed in v1.1: a wallpaper can't move, so it looked dead.
- Lyrics and credits come from free public databases and not every song is covered ([details](docs/LYRICS.md)).
- Windows only. Default font is **Ink Free** (ships with Windows); Segoe Print is the fallback.

## Documentation

- [Install guide](docs/INSTALL.md)
- [Lyrics view and widget](docs/LYRICS.md)
- [Usage guide](docs/USAGE.md)
- [Settings reference](docs/SETTINGS.md)
- [How it works](docs/HOW-IT-WORKS.md), including what didn't work
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Code signing](docs/SIGNING.md)
- [Changelog](CHANGELOG.md)

## Project layout

```
src/Driftime.cs      clock, settings, installer
src/Lyrics.cs        now playing, lyrics lookup, lyrics view, widget
scripts/             build, install, uninstall, set-idle-minutes, sign
bucket/              Scoop manifest
packaging/winget/    winget manifest (prepared, not submitted)
docs/                documentation and screenshots
web/preview.html     early browser prototype (not used by the app)
```

## Licence

[MIT](LICENSE). The visual style is inspired by a clock seen in a live-performance video; no footage, artwork or other assets from it are used.