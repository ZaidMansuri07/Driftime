# Settings reference

Settings are stored in `config.ini` (`key=value`) next to the exe, i.e. `%USERPROFILE%\Driftime\config.ini`; your own presets are in `presets.ini` beside it. Colours are `RRGGBB` hex.

## Presets

| Preset | Look |
|---|---|
| Default | Dark teal stage, white numbers, fat hour hand, Ink Free font |
| Midnight | Deep blue, pale-blue numbers, spear needles |
| Warm Stage | Amber light, cream numbers, arrow needles |
| Neon | Purple glow, cyan numbers, magenta needles, faster floating |
| Chalkboard | Green board, chalk-white, slow floating |
| Paper | Light paper background, black serif numbers, no floating |
| Still | Default look with floating turned off |
| Pure Black | `#000000` background, glow off |

Changing any look control switches the label to **Custom**. **Save as...** makes your own preset. Presets never change the System/Extras-sound/fade/idle settings below.

## Numbers

| Setting (key) | Range | Meaning |
|---|---|---|
| Font style (`Font`) | installed fonts | Default `Ink Free` |
| Bold (`Bold`) | on/off | |
| Glow around numbers (`NumGlow`) | on/off | |
| Number size (`NumSize`) | 40-220 % | |
| Number color (`NumColor`) | colour | |
| Floating speed (`FloatSpeed`) | 0-500 % | 0 = still |
| Floating distance (`FloatAmount`) | 0-400 % | |

## Light

| Setting | Range | Meaning |
|---|---|---|
| Background light on (`LightOn`) | on/off | |
| Light color from (`LightMode`) | Fixed / Windows accent / Time of day | Accent follows your Windows colour; Time of day drifts warm at dawn and dusk, cool at midday and night |
| Light color (`LightColor`) | colour | Used by Fixed |
| Wall color (`BgColor`) | colour | `000000` = pure black |
| Light size (`LightSize`) | 20-300 % | |

## Size

`ClockSize` 30-220 % (default 112), `ClockW` 30-250 % (125), `ClockH` 30-250 % (100).

## Needles

Hour (`H`), minute (`M`), second (`S`) each have a **style** (`Bar`, `Taper`, `Spear`, `Arrow`, `Line`), **length**, **width** and **colour** (`HStyle`, `HLen`, `HWid`, `HColor`, and so on). Defaults: hour Bar 58/36, minute Taper 80/14, second Line 92/4. `SOn` shows or hides the second hand. `Hub` is `Blob`, `Dot` or `None`.

## Extras

| Setting | Meaning |
|---|---|
| Show date (`ShowDate`) | Off / Top left / Top right / Bottom left / Bottom right (e.g. "Tue 15") |
| `DateSize`, `DateColor` | Date size (40-250 %) and colour |
| Soft tick (`SoundOn`, `SoundVol`) | A quiet click every second (primary monitor); off by default |
| Fade (`Fade`) | Fade in (0.9 s) and out (0.45 s) |

## System

| Setting | Meaning |
|---|---|
| Idle minutes (`IdleMin`) | Windows' screensaver wait time, 1-30. Applied on Save. Read from Windows each time the window opens |
| `Preset` | Name of the last chosen preset |
## Lyrics

| Setting (key) | Meaning |
|---|---|
| When music plays, show (`SaverMode`) | `Lyrics view` or `Clock` (screensaver only) |
| Lyrics, Album cover, Title and artist, Written by, Producer and year, Progress bar (`LShowLyrics`, `LShowCover`, `LShowTitle`, `LShowWriter`, `LShowOther`, `LShowBar`) | Show or hide each part |
| Lyrics side (`LSide`) | Left / Right / Center |
| Lyrics size (`LSize`) | 20-80 |
| Timing (`LOffset`) | -3000 to 3000 ms; positive = lyrics later |
| Motif (`Motif`) | Auto, petals, rain, stars, embers, snow, dust, none |
| Colors from (`LColors`), Own color (`LAccent`) | Cover (default) or your own colour |
| Look up lyrics and credits (`Online`) | Off = cached songs only |

## Widget

| Setting (key) | Meaning |
|---|---|
| Show the widget (`WidgetOn`) | Starts or stops the widget |
| Start with Windows (`WidgetStart`) | Adds or removes the startup entry |
| Hide when nothing plays (`WidgetAuto`) | |
| Size (`WidgetSize`), Opacity (`WidgetOpacity`) | Small / Medium / Large; 30-100 |
| Lock position (`WidgetLock`); `WidgetX`, `WidgetY` | Position is saved when you drop the widget |

The widget uses the Show settings from the Lyrics tab. Look settings (Show, side, size, motif, colours) are part of presets; Lyrics mode, timing, online, widget and system settings are not.

## System

`UseSaver` (the "Use Driftime as my screensaver" tick) switches the screensaver on or off in Windows without uninstalling.