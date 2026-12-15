# Troubleshooting

**The screensaver never starts.**
- Check the idle time: `.\scripts\set-idle-minutes.ps1`.
- If the display-off or sleep timer is shorter than the screensaver time, the screen turns off first. Raise those in Settings → System → Power.
- Media playing or a video call can keep Windows from going idle.
- Test it directly: `%USERPROFILE%\Driftime\Driftime.exe /s`.

**The wallpaper isn't updating.**
- Open Task Scheduler → `Driftime Wallpaper`: it should be *Ready* with a 1-minute repeat. Re-run `.\scripts\install.ps1` to recreate it.
- Settings → Personalization → Background must be set to *Picture* (not Slideshow/Spotlight). Driftime sets a picture itself, but a policy or theme sync can override it.
- Run `Driftime.exe /w` by hand and watch the desktop.

**I want my old wallpaper back.**
Open **Driftime** → *Restore my old wallpaper* (temporary: the minute task will replace it again), or run `.\scripts\uninstall.ps1` (permanent).

**The "6" (or the top numbers) are cut off / the clock is too big.**
Lower *Overall size* on the Size tab. The default (112 %) fits 1080p with the taskbar visible; other screen shapes may want a different value.

**The numbers use the wrong font.**
Default is *Ink Free* (ships with Windows 10/11). If it's missing, Segoe Print is used. Pick any installed font on the Numbers tab.

**The lock screen / sign-in screen has no clock.**
Windows only allows a still picture there. Set `%USERPROFILE%\Driftime\wallA.png` as your lock screen picture manually if you like.

**Windows SmartScreen warns about the exe.**
The exe is unsigned and built locally. Build it yourself with `scripts\build.ps1` from the source in this folder.

**Where are my settings?**
`%USERPROFILE%\Driftime\config.ini`. Delete it to return to defaults.
