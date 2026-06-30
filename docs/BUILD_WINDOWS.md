# Windows Build Guide

## Requirements

- Windows 10/11
- .NET 8 SDK
- PowerShell 7 or Windows PowerShell
- Optional: Windows SDK for `signtool.exe`

## Full smoke test

```powershell
cd SysAdminX
.\scripts\backtest-local.ps1
```

## Publish portable EXE

```powershell
cd SysAdminX
.\scripts\publish-win-x64.ps1
```

Output:

```text
src\SysAdminX\bin\Release\net8.0-windows\win-x64\publish\SysAdminX.exe
```

## Optional code signing

```powershell
.\scripts\sign.ps1 -CertificateThumbprint '<YOUR_CERT_THUMBPRINT>'
```
