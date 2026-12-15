<#
 Signs dist\Driftime.exe with an Authenticode code-signing certificate you own.
 Usage: .\sign.ps1 -Pfx cert.pfx -Password (Read-Host -AsSecureString)
 Without a real certificate there is nothing meaningful to sign (see docs/SIGNING.md).
#>
param([Parameter(Mandatory)][string]$Pfx, [Parameter(Mandatory)][securestring]$Password,
      [string]$Exe = (Join-Path (Split-Path $PSScriptRoot -Parent) 'dist\Driftime.exe'),
      [string]$TimestampServer = 'http://timestamp.digicert.com')
$cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($Pfx, $Password)
$sig = Set-AuthenticodeSignature -FilePath $Exe -Certificate $cert -TimestampServer $TimestampServer -HashAlgorithm SHA256
$sig | Format-List Status, StatusMessage, SignerCertificate
if ($sig.Status -ne 'Valid') { throw "Signing failed: $($sig.StatusMessage)" }
