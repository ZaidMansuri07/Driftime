# Troubleshooting

**The screensaver never starts.**
- Check the wait time: `.\scripts\set-idle-minutes.ps1`.
- If the display-off or sleep timer is shorter, the screen turns off first. Raise those in Settings → System → Power.
- Playing media or a video call can keep Windows from going idle.
- Test directly: `%USERPROFILE%\Driftime\Driftime.exe /s`.

**It exits right away when I start it.**
Mouse movement over 12 px, a click or a key exits it. Don't touch the mouse for a second after starting.

**The "6" (or the top numbers) are cut off / the clock is too big.**
Lower *Overall size* on the Size tab. The default fits 1080p with the taskbar visible.

**The numbers use the wrong font.**
Default is *Ink Free* (ships with Windows 10/11); Segoe Print is the fallback. Pick any font on the Numbers tab.

**There's still a "Driftime Wallpaper" task or a Driftime wallpaper from v1.0.**
Run `Driftime.exe /install` (it removes the task). The wallpaper itself is not changed back automatically: choose your wallpaper in Settings → Personalization → Background.

**The lock / sign-in screen has no clock.**
Windows only allows a still picture there.

**SmartScreen warns about the exe.**
It is unsigned: see [SIGNING.md](SIGNING.md), or build it yourself with `scripts\build.ps1`.

**Where are my settings?**
`%USERPROFILE%\Driftime\config.ini` and `presets.ini`. Delete them to return to defaults.