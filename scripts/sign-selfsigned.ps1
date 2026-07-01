<#
.SYNOPSIS
  Creates a self-signed code-signing certificate (if needed), signs SysAdminX.exe
  with it, and trusts it on this machine's current user so it runs without an
  "unknown publisher" warning here.

.NOTES
  A self-signed certificate is NOT accepted by Windows 11 Smart App Control and
  will NOT remove SmartScreen warnings on OTHER machines. For public distribution
  use a real OV/EV code-signing certificate with scripts\sign.ps1.
#>
param(
  [string]$Subject = 'CN=SysAdminX Dev',
  [string]$TimestampServer = 'http://timestamp.digicert.com',
  [string]$ExecutablePath = (Join-Path $PSScriptRoot '..\src\SysAdminX\bin\Release\net8.0-windows\win-x64\publish\SysAdminX.exe')
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $ExecutablePath)) {
  throw "Executable not found: $ExecutablePath. Run publish-win-x64.ps1 first."
}

# 1) Reuse an existing dev cert or create a new self-signed code-signing cert.
$cert = Get-ChildItem Cert:\CurrentUser\My |
  Where-Object { $_.Subject -eq $Subject -and $_.EnhancedKeyUsageList.FriendlyName -contains 'Code Signing' } |
  Select-Object -First 1

if (-not $cert) {
  Write-Host "Creating self-signed code-signing certificate: $Subject"
  $cert = New-SelfSignedCertificate `
    -Type CodeSigningCert `
    -Subject $Subject `
    -CertStoreLocation Cert:\CurrentUser\My `
    -KeyUsage DigitalSignature `
    -KeyExportPolicy Exportable `
    -NotAfter (Get-Date).AddYears(5)
} else {
  Write-Host "Reusing existing certificate: $($cert.Thumbprint)"
}

# 2) Trust the cert for THIS user (Trusted Root + Trusted Publishers) so Windows
#    treats the signed app as from a known publisher on this machine.
foreach ($storeName in @('Root', 'TrustedPublisher')) {
  $store = New-Object System.Security.Cryptography.X509Certificates.X509Store($storeName, 'CurrentUser')
  $store.Open('ReadWrite')
  if (-not ($store.Certificates | Where-Object { $_.Thumbprint -eq $cert.Thumbprint })) {
    $store.Add($cert)
    Write-Host "Added certificate to CurrentUser\$storeName"
  }
  $store.Close()
}

# 3) Sign the executable (with timestamp if the internet is reachable).
Write-Host "Signing $ExecutablePath ..."
try {
  Set-AuthenticodeSignature -FilePath $ExecutablePath -Certificate $cert `
    -HashAlgorithm SHA256 -TimestampServer $TimestampServer | Out-Null
} catch {
  Write-Warning "Timestamping failed ($($_.Exception.Message)). Signing without a timestamp."
  Set-AuthenticodeSignature -FilePath $ExecutablePath -Certificate $cert -HashAlgorithm SHA256 | Out-Null
}

# 4) Report the result.
$sig = Get-AuthenticodeSignature -FilePath $ExecutablePath
Write-Host ""
Write-Host "Signature status : $($sig.Status)"
Write-Host "Signer           : $($sig.SignerCertificate.Subject)"
Write-Host "Thumbprint       : $($sig.SignerCertificate.Thumbprint)"
