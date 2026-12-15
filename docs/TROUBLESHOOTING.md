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

**No lyrics show up.**
- Music must be playing in a player Windows can see (check the media overlay when you press a media key).
- Not every song has timed lyrics; the view then shows the cover and a note.
- Lyrics tab → *Look up lyrics and credits* must be on, and you need internet the first time a song plays.
- Lyrics a little early or late: Lyrics tab → *Timing*.
- Written by / produced by are often empty: MusicBrainz does not have credits for every song.

**The widget doesn't appear.**
Widget tab → *Show the widget* → Save. If *Hide when nothing plays* is on, it only shows while a song is playing or paused. To reset its position, set `WidgetX=-1` in `config.ini`.

**The lock / sign-in screen has no clock.**
Windows only allows a still picture there.

**SmartScreen warns about the exe.**
It is unsigned: see [SIGNING.md](SIGNING.md), or build it yourself with `scripts\build.ps1`.

**Where are my settings?**
`%USERPROFILE%\Driftime\config.ini` and `presets.ini`. Delete them to return to defaults.