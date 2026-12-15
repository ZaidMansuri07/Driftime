<#
.SYNOPSIS  Removes Driftime's screensaver, minute task and shortcut, and puts your old wallpaper back.
.PARAMETER KeepFiles  Leave the install folder (C:\Users\<you>\Driftime) in place.
#>
param([switch]$KeepFiles)
$dir = Join-Path $env:USERPROFILE 'Driftime'
Unregister-ScheduledTask -TaskName 'Driftime Wallpaper' -Confirm:$false -ErrorAction SilentlyContinue
Remove-ItemProperty 'HKCU:\Control Panel\Desktop' SCRNSAVE.EXE -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Driftime.lnk') -ErrorAction SilentlyContinue

# restore the wallpaper Driftime remembered the first time it replaced it
$m = Select-String -Path "$dir\config.ini" -Pattern '^OrigWall=(.+)$' -ErrorAction SilentlyContinue
if ($m) {
  $orig = $m.Matches.Groups[1].Value
  if (Test-Path $orig) {
    Add-Type -Namespace W -Name U -MemberDefinition '[DllImport("user32",CharSet=CharSet.Auto)] public static extern int SystemParametersInfo(int a,int b,string s,int f);'
    [W.U]::SystemParametersInfo(0x14,0,$orig,3) | Out-Null; "Old wallpaper restored: $orig"
  } else { "Your old wallpaper file no longer exists: $orig - set one in Settings > Personalization > Background." }
}
Get-Process Driftime -ErrorAction SilentlyContinue | Stop-Process -Force
if (-not $KeepFiles -and (Test-Path $dir)) { Remove-Item $dir -Recurse -Force; "Removed $dir" }
"Driftime uninstalled."
