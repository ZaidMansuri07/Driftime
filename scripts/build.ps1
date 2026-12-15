<#
.SYNOPSIS  Builds dist\Driftime.exe from src\Driftime.cs.
.NOTES     Needs nothing installed: it uses the C# compiler that ships with Windows (.NET Framework 4).
#>
$root = Split-Path $PSScriptRoot -Parent
$csc  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "C# compiler not found at $csc" }
New-Item -ItemType Directory -Force "$root\dist" | Out-Null
$fw = Split-Path $csc -Parent
& $csc /nologo /target:winexe /optimize+ /out:"$root\dist\Driftime.exe" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll `
  "/r:$fw\System.Runtime.WindowsRuntime.dll" "/r:$fw\System.Runtime.dll" `
  "$root\src\Driftime.cs" "$root\src\Lyrics.cs"
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"Built dist\Driftime.exe ($([int](Get-Item "$root\dist\Driftime.exe").Length) bytes)"
