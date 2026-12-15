# Changelog

Format follows [Keep a Changelog](https://keepachangelog.com/). Versions follow [SemVer](https://semver.org/).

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
