# Usage guide

See also [INSTALL.md](INSTALL.md) for the step-by-step install guide, and [LYRICS.md](LYRICS.md) for lyrics and the widget.

## Install

```powershell
.\scripts\build.ps1                    # or download Driftime.exe from the release
.\scripts\install.ps1 -Minutes 5       # screensaver after 5 min idle (omit -Minutes to keep your current wait time)
```

Same thing without scripts: `Driftime.exe /install 5`. No admin rights needed. It:

1. copies the app to `%USERPROFILE%\Driftime\` (`Driftime.exe` and `Driftime.scr`),
2. registers it as your screensaver,
3. adds a Start menu shortcut **Driftime**,
4. removes the v1.0 "Driftime Wallpaper" task if you had it.

Re-running it updates an existing install and keeps your settings.

## Day to day

Run nothing. The screensaver starts by itself. Open **Driftime** from the Start menu only to change the look.

## How long until it starts (AFK time)

Settings window → **System** tab → slider (1-30 minutes) → Save. This is Windows' own screensaver wait time. Or from a terminal:

```powershell
.\scripts\set-idle-minutes.ps1        # show the current value
.\scripts\set-idle-minutes.ps1 1      # start after 1 minute
```

The **display-off** and **sleep** timers also count idle time. If the display turns off before the screensaver would start, it never appears. Keep them longer (Settings → System → Power).

## Changing the look

Pick a preset or tweak the controls (the preview moves live), then **Save**.

- **Save as...** stores your current look under a name; it appears in the Preset list. **Delete** removes a saved preset.
- **Preview screensaver** saves and starts it; click or move the mouse to return.
- **Reset to Default** loads the Default preset (press Save to keep it).

Closing the window also saves.

## Command line

| Command | What it does |
|---|---|
| `Driftime.exe` / `/c` | Settings window |
| `Driftime.exe /s` | Run the screensaver now (key, click or mouse move exits) |
| `Driftime.exe /widget` | Run the floating widget |
| `Driftime.exe /install [min] [/widget] [/nosaver]` | Install for this user; `/widget` adds the widget, `/nosaver` skips the screensaver |
| `Driftime.exe /uninstall [keep]` | Remove; `keep` leaves the files |
| `Driftime.exe /t out.png` | Self-test: contact sheet |
| `Driftime.exe /ui out.png` | Self-test: drives the settings window |
| `Driftime.exe /st out.txt` | Self-test: runs the screensaver, checks fade in/out |
| `Driftime.exe /lt out.png` | Self-test: lyrics view and widget contact sheet (demo songs) |
| `Driftime.exe /ls out.png` | Renders what is playing right now (needs a player) |

Add `/quiet` to `/install` or `/uninstall` to suppress the confirmation box.

## Uninstall

```powershell
.\scripts\uninstall.ps1           # screensaver, shortcut and folder
.\scripts\uninstall.ps1 -Keep     # keep %USERPROFILE%\Driftime
```