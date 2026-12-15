<#
.SYNOPSIS  Installs Driftime for the current user (no admin needed). Safe to re-run; re-running also updates it.
.PARAMETER Exe          Path to a downloaded Driftime.exe (default: dist\Driftime.exe from a local build).
.PARAMETER IdleMinutes  Minutes of no keyboard/mouse use before the screensaver starts. Default 5.
                        If a screensaver timeout is already set, it is kept unless you pass this explicitly.
#>
param([int]$IdleMinutes = 0, [string]$Exe = "")
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$src  = if ($Exe) { $Exe } else { "$root\dist\Driftime.exe" }
if (-not (Test-Path $src)) { throw "Driftime.exe not found at $src - download it from the Releases page, or run scripts\build.ps1." }
$dir  = Join-Path $env:USERPROFILE 'Driftime'
New-Item -ItemType Directory -Force $dir | Out-Null
Get-Process Driftime -ErrorAction SilentlyContinue | Stop-Process -Force
Copy-Item $src "$dir\Driftime.exe" -Force
Copy-Item $src "$dir\Driftime.scr" -Force            # screensavers must use the .scr extension

# 0) upgrade from the old "MarkerClock" name (settings + remembered wallpaper are kept)
$old = Join-Path $env:USERPROFILE 'MarkerClock'
if (Test-Path "$old\config.ini") { if (-not (Test-Path "$dir\config.ini")) { Copy-Item "$old\config.ini" "$dir\config.ini" } }
Unregister-ScheduledTask -TaskName 'MarkerClock Wallpaper' -Confirm:$false -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Marker Clock.lnk') -ErrorAction SilentlyContinue
if (Test-Path $old) { Get-Process MarkerClock -ErrorAction SilentlyContinue | Stop-Process -Force; Remove-Item $old -Recurse -Force }

# 1) screensaver
$k = 'HKCU:\Control Panel\Desktop'
Set-ItemProperty $k SCRNSAVE.EXE "$dir\Driftime.scr"
Set-ItemProperty $k ScreenSaveActive '1'
if ($IdleMinutes -gt 0) { Set-ItemProperty $k ScreenSaveTimeOut ([string]($IdleMinutes * 60)) }
elseif (-not (Get-ItemProperty $k).ScreenSaveTimeOut) { Set-ItemProperty $k ScreenSaveTimeOut '300' }

# 2) wallpaper refresh every minute while you are signed in (also on battery)
$act  = New-ScheduledTaskAction -Execute "$dir\Driftime.exe" -Argument '/w'
$trg  = New-ScheduledTaskTrigger -Once -At (Get-Date).Date -RepetitionInterval (New-TimeSpan -Minutes 1)
$set  = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable `
          -ExecutionTimeLimit (New-TimeSpan -Minutes 1) -MultipleInstances IgnoreNew
$prin = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive
Register-ScheduledTask -TaskName 'Driftime Wallpaper' -Action $act -Trigger $trg -Settings $set -Principal $prin -Force | Out-Null

# 3) Start Menu shortcut: open it only when you want to change something
$lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'Driftime.lnk'
$s = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
$s.TargetPath = "$dir\Driftime.exe"; $s.WorkingDirectory = $dir; $s.Save()

$mins = [int]((Get-ItemProperty $k).ScreenSaveTimeOut) / 60
"Installed to $dir  |  screensaver after $mins min idle  |  wallpaper refresh every 1 min"
