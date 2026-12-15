<#
 Installs Driftime for the current user (no admin needed). Pick what you want:
   .\install.ps1                      screensaver + Start menu shortcut (default)
   .\install.ps1 -Minutes 5           ...and set the screensaver wait time
   .\install.ps1 -Widget              also start the floating lyrics widget (and with Windows)
   .\install.ps1 -Widget -NoScreensaver   widget only, leave your screensaver alone
 Builds the exe first if there isn't one (or use -Exe path\to\Driftime.exe).
#>
param([int]$Minutes = 0, [switch]$Widget, [switch]$NoScreensaver, [string]$Exe)
$root = Split-Path $PSScriptRoot -Parent
if (-not $Exe) { $Exe = Join-Path $root 'dist\Driftime.exe' }
if (-not (Test-Path $Exe)) { & (Join-Path $PSScriptRoot 'build.ps1') }
$a = @('/install')
if ($Minutes -gt 0) { $a += $Minutes }
if ($Widget) { $a += '/widget' }
if ($NoScreensaver) { $a += '/nosaver' }
$a += '/quiet'
Start-Process $Exe -ArgumentList $a -Wait
'Done. Open "Driftime" from the Start menu to change the look, lyrics and widget.'