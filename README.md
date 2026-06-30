# SysAdminX

SysAdminX is a portable Windows IT admin toolkit built with C#/.NET 8 and WPF using a Windows 11 Settings-style Fluent visual shell.

## Phase 1 implemented

- App shell with left navigation for all requested modules.
- Separate module folder/ViewModel namespace for every requested module.
- Windows Health module with live 3-second refresh while the view is active:
  - CPU usage
  - RAM usage
  - Disk free/used space for fixed drives
  - Top 10 startup entries from WMI
  - OS version/build
  - Uptime
  - Pending Windows Updates count, cached to avoid expensive checks every refresh
  - Provider warnings and timeouts surfaced in UI
- Live Diagnostics module:
  - Runs Windows Health checks
  - Ping check against `8.8.8.8`
  - DNS resolution check
  - SMART / disk health via WMI where available, with fallback to `Win32_DiskDrive.Status`
  - Offline Mode can skip network diagnostics
  - Generates clean color-coded HTML reports under `Reports` next to the executable, with temp fallback if unwritable
  - Exports the latest run to PDF
- Reporting module:
  - Lists generated HTML/PDF reports
  - Opens selected reports
  - Deletes selected reports
  - Opens the Reports folder
- Settings:
  - Offline Mode toggle
  - Skip network diagnostics in Offline Mode
  - Dark/light theme toggle
  - English/Hindi language stub
  - Open/clear logs
  - Open/clear reports
  - Reset settings
  - About/version/runtime/admin/path information
- Rolling fail-safe log files under `Logs` next to the executable, with temp fallback if unwritable.
- Administrator detection with one-click relaunch-as-admin for deeper WMI/SMART/Windows Update checks.
- App manifest with DPI awareness and portable `asInvoker` launch behavior.
- Global exception logging.
- Unit test project scaffold.
- GitHub Actions Windows build/test/publish workflow.
- Code-signing script placeholder.

## Build and run

Requires Windows with .NET 8 SDK. WPF/System.Management checks cannot be fully tested on Linux/macOS.

```powershell
cd SysAdminX
dotnet restore
dotnet build .\SysAdminX.sln -c Release
```

For a fuller Windows-side smoke test, run:

```powershell
cd SysAdminX
.\scripts\backtest-local.ps1
```

## Publish as single-file portable EXE

```powershell
cd SysAdminX
.\scripts\publish-win-x64.ps1
```

Or run directly:

```powershell
cd SysAdminX\src\SysAdminX
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

The portable executable is emitted under:

```text
bin\Release\net8.0-windows\win-x64\publish\SysAdminX.exe
```

Copy `SysAdminX.exe` to a USB drive. On first launch it prefers to create sibling folders/files:

```text
Logs\
Reports\
SysAdminX.settings.json
```

If the executable folder is read-only, it falls back to:

```text
%TEMP%\SysAdminX\Logs
%TEMP%\SysAdminX\Reports
%TEMP%\SysAdminX\SysAdminX.settings.json
```

## Optional code signing

```powershell
cd SysAdminX
.\scripts\sign.ps1 -CertificateThumbprint '<YOUR_CERT_THUMBPRINT>'
```

## Notes

- The UI is WPF with Fluent/WinUI-inspired styling and Windows dark title bar/Mica hints through DWM where supported. It avoids installer-only runtime dependencies.
- Some WMI checks, Windows Update COM checks, and SMART data may require local admin privileges or may be unavailable depending on hardware/vendor/provider support.
- Actual WinUI 3 controls are not used; this is WPF with Fluent-style design to preserve portable single-file distribution.
