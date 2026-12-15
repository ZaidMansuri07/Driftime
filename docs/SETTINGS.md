# Settings reference

Settings are stored in `config.ini` (plain `key=value`) next to the exe, i.e. `%USERPROFILE%\Driftime\config.ini`. You normally edit them through the settings window; the key names are listed for reference. Colours are `RRGGBB` hex.

## Presets

| Preset | Look |
|---|---|
| Default | Dark teal stage, white numbers, fat hour hand, Ink Free font |
| Midnight | Deep blue, pale-blue numbers, spear needles, blue second hand |
| Warm Stage | Amber light, cream numbers, arrow needles, orange second hand |
| Neon | Purple glow, cyan numbers, magenta needles, faster floating |
| Chalkboard | Green board, chalk-white, slow floating |
| Paper | Light paper background, black serif numbers, red second hand, no floating |
| Still | Default look with floating turned off |
| Pure Black | `#000000` background, glow off (good for OLED / very dark rooms) |

Changing any control switches the preset label to **Custom**.

## Numbers

| Setting (key) | Range | Meaning |
|---|---|---|
| Font style (`Font`) | any installed font | Default `Ink Free`; falls back to Segoe Print |
| Bold (`Bold`) | on/off | Bold weight if the font has one |
| Glow around numbers (`NumGlow`) | on/off | Soft halo around each number |
| Number size (`NumSize`) | 40-220 % | Size of all numbers |
| Number color (`NumColor`) | colour | |
| Floating speed (`FloatSpeed`) | 0-500 % | 0 = numbers stand still (screensaver only) |
| Floating distance (`FloatAmount`) | 0-400 % | How far numbers drift (screensaver only) |

## Light

| Setting | Range | Meaning |
|---|---|---|
| Background light on (`LightOn`) | on/off | The soft glow behind the clock |
| Light color (`LightColor`) | colour | Glow centre colour |
| Wall color (`BgColor`) | colour | Background; `000000` = pure black |
| Light size (`LightSize`) | 20-300 % | Glow radius |

## Size

| Setting | Range | Meaning |
|---|---|---|
| Overall size (`ClockSize`) | 30-220 % | Default 112 |
| Width (`ClockW`) | 30-250 % | Horizontal stretch, default 125 |
| Height (`ClockH`) | 30-250 % | Vertical stretch, default 100 |

## Needles

Each of hour (`H`), minute (`M`) and second (`S`) has its own **style** (`Bar`, `Taper`, `Spear`, `Arrow`, `Line`), **length** (% of the clock radius), **width** (thousandths of the clock height) and **colour**.

| Hand | Default style | Length | Width |
|---|---|---|---|
| Hour | Bar | 58 | 36 |
| Minute | Taper | 80 | 14 |
| Second | Line | 92 | 4 |

- **Show seconds** (`SOn`) turns the second hand off (it only appears in the screensaver anyway).
- **Hub** (`Hub`): `Blob` (big centre cap), `Dot`, or `None`.

## Internal keys

`Preset` (last chosen preset name) and `OrigWall` (the path of your original wallpaper, recorded the first time Driftime replaced it, used by "Restore my old wallpaper" and `uninstall.ps1`). Don't delete `OrigWall` if you want to be able to restore.
