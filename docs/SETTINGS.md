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