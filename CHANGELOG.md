# Changelog

Format follows [Keep a Changelog](https://keepachangelog.com/). Versions follow [SemVer](https://semver.org/).

## [1.2.1] - 2026-12-15

### Fixed
- The screensaver sometimes did not start after installing or changing the wait time: Windows only re-reads screensaver settings written to the registry after a sign-out unless it is told. Driftime now tells Windows (the same call the Control Panel makes) when it installs, uninstalls, or saves the idle time or the "use as screensaver" switch.

## [1.2.0] - 2026-12-15

### Added
- **Lyrics screensaver:** when a song is playing, the screensaver shows time-synced lyrics (word by word), cover, title, artist, written by, produced by, year and a progress bar. The clock stays the default when nothing plays.
- **Song-based theme:** colours from the album cover; a falling motif (petals, rain, stars, embers, snow, dust) picked from the title and lyrics; or force a motif or your own colour.
- **Floating widget** (`Driftime.exe /widget`): small always-on-top card with cover, song and current lyric line; draggable, lockable, size and opacity options, optional start with Windows.
- Every part can be shown or hidden and styled (Lyrics and Widget tabs). Lookups can be switched off; results are cached.
- Independent parts: `/install [min] [/widget] [/nosaver]`; "Use Driftime as my screensaver" and "Show the widget" switches in settings.
- `/lt` and `/ls` self-tests; install guide and lyrics docs.

### Notes
- Lyrics come from LRCLIB and credits from MusicBrainz (both free, no account). Only artist, title, album and length are sent.

## [1.1.0] - 2026-12-15

Driftime is now a **screensaver only**. The v1.0 wallpaper mode was removed because a still wallpaper next to a moving screensaver looked dead.

### Added
- **Your own presets:** "Save as..." and "Delete" in the settings window (stored in `presets.ini`).
- **Idle time slider** (1-30 min) on a new System tab.
- **Multi-monitor:** the screensaver covers every monitor.
- **Date in a corner** (Extras tab), with size and colour.
- **Light colour modes:** Fixed, Windows accent colour, Time of day.
- **Soft tick** every second (off by default) and **fade in/out**.
- **Self-installing exe:** `Driftime.exe /install [minutes]` and `/uninstall`; scripts are thin wrappers.
- Scoop manifest, winget manifest (prepared), `scripts/sign.ps1` and `docs/SIGNING.md`.
- `/st` self-test (fade in/out); `/ui` now covers user presets and system settings.

### Removed
- Wallpaper mode (`/w`), the "Driftime Wallpaper" scheduled task, "Restore my old wallpaper". `/install` removes the old task.

### Fixed
- The mouse-jitter threshold and quit handling are shared across all monitors.

## [1.0.0] - 2026-12-15

First complete release.

### Added
- Marker-style analog clock renderer: hand-placed floating numbers, fat hour hand with centre blob, tapered minute hand, thin second hand, soft background glow.
- **Screensaver mode** (`Driftime.exe /s`): live seconds and floating numbers; exits on key, click or mouse movement.
- **Wallpaper mode** (`Driftime.exe /w`): renders the current time to a wallpaper image and applies it, then exits (used by a once-a-minute scheduled task).
- **Settings window** with live preview: tabs for Numbers, Light, Size, Needles; sliders, colour pickers, preset dropdown; Save, "Save + set wallpaper now", "Restore my old wallpaper", "Reset to Default".
- **8 presets:** Default, Midnight, Warm Stage, Neon, Chalkboard, Paper, Still, Pure Black.
- **5 needle styles** per hand: Bar, Taper, Spear, Arrow, Line; three hub styles: Blob, Dot, None.
- Per-element customisation: font, bold, number size/colour/glow, floating speed and distance, light colour/size/on-off, wall colour, overall clock size, width and height, needle length/width/colour.
- Self-test modes: `/t <png>` (contact sheet of presets, needles, sizes) and `/ui <png>` (drives the settings UI and reports).
- Scripts: `build`, `install` (screensaver + minute task + Start menu shortcut), `uninstall` (restores the old wallpaper), `set-idle-minutes`.

### Notes
- Default clock is 112% size and 125% width, shifted up so the "6" clears the taskbar on 1080p screens.
- Renamed from the working title "MarkerClock" to Driftime; the installer migrates settings and removes the old install.
