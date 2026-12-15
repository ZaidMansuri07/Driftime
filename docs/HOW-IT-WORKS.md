# How it works

## One exe, four jobs

`src/Driftime.cs` (~390 lines, no dependencies beyond Windows) contains:

| Piece | Role |
|---|---|
| `Config` | Reads/writes `config.ini`; defines the presets |
| `Renderer` | Draws the whole clock with GDI+ onto any `Graphics` (screen, preview, or a bitmap). Number outlines are built once (`GraphicsPath`) and cached |
| `Saver` | Full-screen form for screensaver mode; ~25 fps; exits on input |
| `Settings` | The settings window: dark UI, live preview, bindings between controls and `Config` |
| `Native` | Applies the wallpaper (`SystemParametersInfo`) and remembers your original one |

All four modes share `Renderer`, so the preview, the screensaver and the wallpaper always look the same.

## Why a screensaver + a minute-by-minute wallpaper?

The goal was a clock that is both live and almost free in RAM. Windows only offers two places to put your own pixels in a way that survives normal use:

1. **The wallpaper** - a still image. Re-rendered every minute by a scheduled task (`Driftime.exe /w`, about one second of CPU, then the process ends, so 0 MB between updates).
2. **The screensaver** - a program Windows launches after idle time. It can animate freely, and its RAM use only matters while you're away.

Together: static-but-correct while you work, live while you're away.

## What was tried and did not work

Recorded so nobody repeats it.

- **Live lock / sign-in screen clock.** Not possible: Windows 10/11 lock and sign-in screens only display a still image (plus Windows' own digital clock). Wallpaper engines can't run there.
- **Live wallpaper without an engine (own window behind the desktop icons).** Tried three ways on Windows 11 build 26300 (a child window of the WorkerW window, a child of Progman placed under `SHELLDLL_DefView`, and drawing directly onto the wallpaper window's DC). Windows reported the window as visible and correctly z-ordered, but nothing was composed on screen (verified with real screenshots). Recent Windows 11 builds changed how the desktop is composed, and engines like Lively use additional workarounds. This path was dropped; it also used ~50 MB RAM because of the .NET runtime.
- **Syncing the laptop keyboard backlight colour.** On the test machine (Gigabyte G5 MF) the keyboard is a Sunplus HID device with a vendor-specific control channel and no Windows Dynamic Lighting (LampArray) support, and no vendor software installed. Not attempted.

## Wallpaper details

- Rendered at the primary screen's pixel size (the process is DPI-aware).
- Two alternating file names (`wallA.png` / `wallB.png`) so Windows always reloads the image.
- The first time Driftime replaces a wallpaper it records the previous one in `OrigWall`.
- Scheduled task: `Driftime Wallpaper`, every 1 minute, current user, runs on battery, 1-minute limit, no overlapping runs.

## Screensaver details

- Registered under `HKCU\Control Panel\Desktop` (`SCRNSAVE.EXE`, `ScreenSaveActive`, `ScreenSaveTimeOut`). Per-user, no admin.
- Windows starts `Driftime.scr /s`; the "Settings" button runs `/c`; the tiny preview pane (`/p`) is intentionally left blank.
- Mouse jitter under 12 px is ignored so a bumped desk doesn't cancel it.

## Testing

No test framework; the exe has two self-test modes:

- `Driftime.exe /t out.png` renders every preset, every needle style, large/wide sizes, a font change and a no-glow variant at a fixed time (10:10:30) into one contact sheet for eyeballing.
- `Driftime.exe /ui out.png` opens the settings window and drives it like a user (load a preset, move a slider, change needle styles, toggles, colour, font, back to Default), then writes `out.png.txt` with what each control did, plus screenshots of the tabs.

## Possible future work

Multi-monitor support; a seconds-resolution wallpaper (e.g. 10 s) as an opt-in; user-saved presets; a GitHub release with a prebuilt exe.
