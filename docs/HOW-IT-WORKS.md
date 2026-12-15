# How it works

## One exe, several jobs

`src/Driftime.cs` (clock, settings, installer) and `src/Lyrics.cs` (now playing, lyrics, widget) have no dependencies beyond Windows and the .NET Framework that ships with it. Pieces:

| Piece | Role |
|---|---|
| `Config`, `UserPresets` | `config.ini`, built-in presets, your own presets (`presets.ini`) |
| `Looks` | Background light colour: fixed, Windows accent, time of day |
| `Renderer` | Draws the whole clock with GDI+ onto any `Graphics`. Number outlines are built once and cached |
| `Saver` | One borderless full-screen form per monitor; ~25 fps; fade in/out; optional tick; exits on input |
| `Settings` | Dark settings window, live preview, bindings to `Config` |
| `Installer` | `/install` and `/uninstall`: copies itself, registers the screensaver, Start menu shortcut |
| `Wr` | Reads "now playing" (title, artist, position, cover, play state) from the Windows media session manager. The WinRT types are called through reflection, so no Windows SDK is needed |
| `Lookup`, `Hub` | Looks up timed lyrics (LRCLIB) and credits (MusicBrainz) on a background thread, caches them, derives the cover palette and the motif, and keeps the current song |
| `LyricsRenderer`, `Motifs` | Draws the lyrics view and the widget card, plus the falling petals/rain/stars/embers/snow |
| `Widget` | The small always-on-top window (its own process, `/widget`, single instance) |
| `Sys` | Registry helpers (idle time, Windows accent colour) |

The preview, the screensaver and the self-test sheets all use `Renderer`, so they always look the same.

## Screensaver details

- Registered under `HKCU\Control Panel\Desktop` (`SCRNSAVE.EXE`, `ScreenSaveActive`, `ScreenSaveTimeOut`). Per user, no admin.
- Windows starts `Driftime.scr /s`; the screensaver dialog's Settings button runs `/c`; the tiny preview pane (`/p`) is left blank.
- Mouse jitter under 12 px is ignored so a bumped desk doesn't cancel it.
- Fade uses window opacity (0.9 s in, 0.45 s out). The tick is a 25 ms click generated in memory and played with `SoundPlayer`.
- The idle time is Windows' own setting; Driftime just reads and writes it.
## What was tried and did not work

Recorded so nobody repeats it.

- **Live lock / sign-in screen clock.** Not possible: Windows 10/11 lock and sign-in screens only display a still image (plus Windows' own digital clock). Wallpaper engines can't run there.
- **Live wallpaper without an engine (own window behind the desktop icons).** Tried three ways on Windows 11 build 26300 (a child window of the WorkerW window, a child of Progman placed under `SHELLDLL_DefView`, and drawing directly onto the wallpaper window's DC). Windows reported the window as visible and correctly z-ordered, but nothing was composed on screen (verified with real screenshots). Recent Windows 11 builds changed how the desktop is composed, and engines like Lively use additional workarounds. This path was dropped; it also used ~50 MB RAM because of the .NET runtime.
- **Syncing the laptop keyboard backlight colour.** On the test machine (Gigabyte G5 MF) the keyboard is a Sunplus HID device with a vendor-specific control channel and no Windows Dynamic Lighting (LampArray) support, and no vendor software installed. Not attempted.

- **A minute-by-minute wallpaper (v1.0).** Worked technically (a scheduled task re-rendered the wallpaper), but a still image next to a moving screensaver looked dead, so it was removed in v1.1.

## Lyrics details

- Windows publishes what each player is playing through the System Media Transport Controls (the media overlay). `Wr` asks for the session that is playing, once a second.
- Lyrics are matched by artist, title, album and length (LRCLIB `get`, then a search fallback). Only synced lyrics are used.
- Credits come from MusicBrainz: recording search, then the recording's work relations (writer/composer/lyricist) and producer relations. It is rate-limited and not complete, so the fields can be empty.
- The motif is chosen by counting whole-word keywords (flower, rain, night, fire, snow and friends) in the title (weighted) and lyrics; no match gives dust.
- The widget and the screensaver are separate on purpose: the widget is a process that stays running (a few dozen MB); the screensaver exists only while you are away.

## Testing

No test framework; the exe has self-test modes, run in CI:

- `/t out.png` renders every preset, needle style, size, date corner and light mode into one contact sheet (and writes `out.png.txt` with the time-of-day colours).
- `/ui out.png` drives the settings window like a user (presets, sliders, toggles, saving/reloading/deleting a user preset, checking that system settings survive preset changes) and writes `out.png.txt` plus a screenshot of each tab.
- `/lt out.png` renders the lyrics view (several themes, layouts, hidden parts) and the widget with demo songs, and checks the LRC parser, motif choice and palette code (`out.png.txt`).
- `/st out.txt` runs the real screensaver and checks that it fades in, fades out on request and closes.