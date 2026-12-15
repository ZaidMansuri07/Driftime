<# Removes Driftime (screensaver, shortcut, installed files). Add -Keep to leave the files. #>
param([switch]$Keep)
$exe = Join-Path $env:USERPROFILE 'Driftime\Driftime.exe'
if (-not (Test-Path $exe)) { $exe = Join-Path (Split-Path $PSScriptRoot -Parent) 'dist\Driftime.exe' }
$a = @('/uninstall'); if ($Keep) { $a += 'keep' }
$a += '/quiet'; Start-Process $exe -ArgumentList $a -Wait
'Driftime removed.'

