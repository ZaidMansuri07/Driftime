# Lyrics view and widget

When a song is playing, the screensaver can show its lyrics instead of the clock, and a small floating **widget** can show the song and the current line while you work. Both are optional and independent: use the clock only, the lyrics only, the widget only, or all of them.

![Lyrics view and widget](lyrics.png)

## What you see

- **Lyrics**, time-synced: the current line is big and its words light up as they are sung; the lines around it fade.
- **Cover, title, artist, album, written by, produced by, year, progress bar.** Each one can be turned off (Lyrics tab).
- **A theme that follows the song:** colours come from the album cover, and the falling motif (petals, rain, stars, embers, snow or dust) is picked from the title and lyrics. For example a song about flowers gets drifting petals, one about rain gets rain. This is keyword-based, so abstract songs just get soft drifting dust. You can force any motif or your own colour.

## Where the data comes from (all free, no account)

| What | Source | Sent |
|---|---|---|
| What is playing, position, cover | Windows itself (the media session Spotify and others publish) | nothing leaves your PC |
| Timed lyrics | [LRCLIB](https://lrclib.net) | artist, title, album, length |
| Written by, produced by, year | [MusicBrainz](https://musicbrainz.org) | artist and title |

Results are cached in `cache\` next to the exe, so a song is looked up once. **Lyrics tab → Look up lyrics and credits** turns lookups off (cached songs still work). Not every song has timed lyrics or credits; then you see the cover and title and a short note, or nothing for the missing fields. Spotify's own lyrics are not available to other programs, which is why a public lyrics database is used.

## Using it

- **Screensaver:** Lyrics tab → *When music plays, show* = *Lyrics view* (default) or *Clock*. With no music you always get the clock. If a song starts or stops while the screensaver is up, it switches by itself.
- **Widget:** Widget tab → *Show the widget*. Drag it anywhere, right-click for *Lock position / Settings / Close*. Options: size, opacity, start with Windows, hide when nothing is playing. It is a small separate process (about 40-60 MB while running); the screensaver alone uses no memory when you are not away.
- **Timing off?** Lyrics tab → *Timing (ms)* shifts the lyrics earlier or later (useful with Bluetooth delay).
- The preview in the settings window shows a made-up demo song unless something is really playing.

## Limits

- Lyrics need a song Windows can see (Spotify desktop app, browsers, most players). Position is reported by the player and can lag a moment after you seek.
- The widget is a normal always-on-top window. It cannot sit behind your desktop icons (Windows 11 doesn't allow that for ordinary programs).