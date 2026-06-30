param(
  [Parameter(Mandatory = $true)]
  [string]$CertificateThumbprint,

  [string]$TimestampServer = 'http://timestamp.digicert.com',

  [string]$ExecutablePath = (Join-Path $PSScriptRoot '..\src\SysAdminX\bin\Release\net8.0-windows\win-x64\publish\SysAdminX.exe')
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $ExecutablePath)) {
  throw "Executable not found: $ExecutablePath. Run publish-win-x64.ps1 first."
}

$signtool = Get-Command signtool.exe -ErrorAction SilentlyContinue
if (-not $signtool) {
  throw 'signtool.exe was not found. Install Windows SDK or run from a Developer PowerShell.'
}

& $signtool.Source sign /fd SHA256 /tr $TimestampServer /td SHA256 /sha1 $CertificateThumbprint $ExecutablePath
& $signtool.Source verify /pa /v $ExecutablePath
Write-Host "Signed and verified: $ExecutablePath" -ForegroundColor Green
