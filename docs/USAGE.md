# Usage guide

## Install

```powershell
.\scripts\build.ps1
.\scripts\install.ps1                 # screensaver after 5 min idle (keeps an existing timeout)
.\scripts\install.ps1 -IdleMinutes 10 # or choose the idle time up front
```

The installer (no admin rights needed):

1. copies the app to `%USERPROFILE%\Driftime\` (`Driftime.exe` and `Driftime.scr`),
2. registers it as your screensaver,
3. creates a scheduled task **Driftime Wallpaper** that redraws the wallpaper once a minute,
4. adds a Start menu shortcut **Driftime**.

Re-running the installer updates an existing install and keeps your settings.

## Day to day

You don't need to run anything. The wallpaper updates itself and the screensaver starts by itself. Open **Driftime** from the Start menu only to change how it looks.

## Changing the idle time (how long you can be AFK)

The screensaver starts after the idle time: no keyboard or mouse input for that long. Default: **5 minutes**.

```powershell
.\scripts\set-idle-minutes.ps1        # show the current value
.\scripts\set-idle-minutes.ps1 10     # start after 10 minutes
```

You can also use Settings → Personalization → Lock screen → Screen saver → "Wait".

Important: the **display-off** and **sleep** timers also count idle time. If the display turns off after 3 minutes, a 5-minute screensaver never appears. The script prints your current display-off time so you can check. (On the machine this was built on, both are set to "never".)

## Changing the look

Open **Driftime** → pick a preset or tweak the sliders (the preview moves live) → **Save**.

- **Save**: keeps the settings. The wallpaper picks them up within a minute; the screensaver uses them next time it starts.
- **Save + set wallpaper now**: also redraws the wallpaper immediately.
- **Restore my old wallpaper**: puts back the wallpaper you had before Driftime. The minute task will replace it again; uninstall to stop that.
- **Reset to Default**: loads the Default preset (press Save to keep it).

Closing the window also saves.

## Command line

| Command | What it does |
|---|---|
| `Driftime.exe` | Settings window |
| `Driftime.exe /s` | Run the screensaver now (click, key or move the mouse to exit) |
| `Driftime.exe /w` | Redraw the wallpaper once and exit |
| `Driftime.exe /c` | Settings window (what Windows' screensaver "Settings" button runs) |
| `Driftime.exe /t out.png` | Self-test: contact sheet of presets, needles and sizes |
| `Driftime.exe /ui out.png` | Self-test: drives the settings UI and writes a report next to the PNG |

## Uninstall

```powershell
.\scripts\uninstall.ps1               # removes screensaver, task, shortcut, folder; restores old wallpaper
.\scripts\uninstall.ps1 -KeepFiles    # keep %USERPROFILE%\Driftime
```
