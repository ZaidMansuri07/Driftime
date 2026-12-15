# Install guide

Windows 10 or 11. No admin rights, no installer, nothing else to install. You can use the **clock screensaver**, the **lyrics screensaver**, the **floating widget**, or any mix: each works without the others.

## 1. Get Driftime.exe

Pick one:

- **Download:** [Driftime.exe from the latest release](https://github.com/ZaidMansuri07/Driftime/releases/latest). Windows SmartScreen may warn because the exe is unsigned (More info, then Run anyway). The release lists its SHA-256 so you can check the file: `Get-FileHash Driftime.exe`.
- **Build it yourself** (no SDK, uses the compiler that ships with Windows):
  ```powershell
  git clone https://github.com/ZaidMansuri07/Driftime
  cd Driftime
  .\scripts\build.ps1
  ```
  The exe is then `dist\Driftime.exe`.
- **Scoop:** `scoop install https://raw.githubusercontent.com/ZaidMansuri07/Driftime/main/bucket/driftime.json`

## 2. Install the parts you want

Run these in PowerShell, in the folder that has `Driftime.exe` (use `dist\Driftime.exe` if you built it).

| You want | Command |
|---|---|
| Clock screensaver (and lyrics screensaver when music plays), starts after 5 min idle | `.\Driftime.exe /install 5` |
| Same, plus the floating widget, starting with Windows | `.\Driftime.exe /install 5 /widget` |
| Only the widget, leave my screensaver alone | `.\Driftime.exe /install /widget /nosaver` |

Leave the number off to keep your current screensaver wait time. The script versions are `scripts\install.ps1 -Minutes 5 [-Widget] [-NoScreensaver]`.

The installer copies the app to `%USERPROFILE%\Driftime\`, adds a Start menu shortcut called **Driftime**, and (if you asked for them) registers the screensaver and the widget. Re-running it updates an existing install and keeps your settings.

## 3. Change anything later

Open **Driftime** from the Start menu. Every option is there, including turning the screensaver or the widget on and off (System and Widget tabs), so you never need the command line again.

## Lyrics and the widget need music

Play a song in Spotify (or any player that shows up in the Windows media overlay). Lyrics are looked up online for free; see [LYRICS.md](LYRICS.md) for what is sent and how to turn it off.

## Remove it

```powershell
.\Driftime.exe /uninstall          # removes the screensaver, widget, shortcut and files
.\Driftime.exe /uninstall keep     # keeps %USERPROFILE%\Driftime (your settings)
```