<#
 Installs Driftime for the current user: the screensaver, a Start menu shortcut.
 Usage: .\install.ps1 [-Minutes 5] [-Exe path\to\Driftime.exe]
 No admin needed. Builds the exe first if there isn't one.
#>
param([int]$Minutes = 0, [string]$Exe)
$root = Split-Path $PSScriptRoot -Parent
if (-not $Exe) { $Exe = Join-Path $root 'dist\Driftime.exe' }
if (-not (Test-Path $Exe)) { & (Join-Path $PSScriptRoot 'build.ps1') }
$args2 = @('/install'); if ($Minutes -gt 0) { $args2 += $Minutes }
$args2 += '/quiet'; Start-Process $Exe -ArgumentList $args2 -Wait
'Done. Open "Driftime" from the Start menu to change the look.'

