<#
.SYNOPSIS  Sets how many minutes of no keyboard/mouse use before the Driftime screensaver starts.
.EXAMPLE   .\set-idle-minutes.ps1 10      # start after 10 minutes
.EXAMPLE   .\set-idle-minutes.ps1         # just show the current value
#>
param([int]$Minutes = 0)
$k = 'HKCU:\Control Panel\Desktop'
if ($Minutes -gt 0) {
  if ($Minutes -lt 1 -or $Minutes -gt 1000) { throw "Use 1-1000 minutes." }
  Set-ItemProperty $k ScreenSaveTimeOut ([string]($Minutes * 60)); Set-ItemProperty $k ScreenSaveActive '1'
}
$cur = (Get-ItemProperty $k).ScreenSaveTimeOut
if ($cur) { "Screensaver starts after $([int]$cur / 60) min of no keyboard/mouse input." } else { "No screensaver timeout is set." }
# The display-off / sleep timers also count idle time; if they are shorter than this, the screen turns off first.
$v = (powercfg /q SCHEME_CURRENT SUB_VIDEO VIDEOIDLE) -join "`n"
$ac = [regex]::Match($v,'Current AC Power Setting Index: 0x([0-9a-f]+)').Groups[1].Value
$dc = [regex]::Match($v,'Current DC Power Setting Index: 0x([0-9a-f]+)').Groups[1].Value
if ($ac -and $dc) { "Display turns off after: plugged in $([Convert]::ToInt32($ac,16)/60) min, battery $([Convert]::ToInt32($dc,16)/60) min (0 = never). Keep these longer than the screensaver time." }
