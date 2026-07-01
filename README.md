# SysAdminX v2.0 - Mega Refactor

![Build Status](https://github.com/ashwanisingh2/SysAdminX/actions/workflows/dotnet-desktop.yml/badge.svg)

SysAdminX is a portable Windows IT admin toolkit built with .NET 8 WPF. Zero telemetry. Offline-first.

## New Modules Added in v2.0
| Icon | Module | Category | Admin Required |
|---|---|---|---|
| &#xE80F; | Home Dashboard | Dashboard | No |
| &#xEA07; | Services Manager | Management | Yes |
| &#xE8F2; | Scheduled Tasks | Management | No |
| &#xE914; | Windows Update | Management | Yes |
| &#xE716; | User Accounts | Management | Yes |
| &#xE946; | Driver Manager | Management | No |
| &#xE9F4; | Event Viewer Analyzer | Diagnostics | No |
| &#xE823; | Registry Tools | Tools | Yes |
| &#xE713; | Defender Center | Security | No |
| &#xE75F; | Remote PowerShell | Enterprise | Yes |

*See [docs/MODULES.md](docs/MODULES.md) for the full list of 48 modules.*


# SysAdminX

SysAdminX is a portable Windows IT admin toolkit built with C#/.NET 8 and WPF using a Windows 11 Settings-style Fluent visual shell.

## Phase 3 implemented

- **Software Manager**: full installed-software inventory from the registry (name, version, publisher, size, install date) with live filter and one-click uninstall.
- **Backup**: folder backup to a destination as copied files or a timestamped ZIP archive, with progress, cancel, and open-output.
- **Monitoring**: live CPU, memory, and disk activity via performance counters, with a rolling 60-sample history graph and pause/resume.
- **Active Directory**: domain/forest/DC detection and search of users, groups, and computers (domain-joined machines).
- **Remote Support**: launcher for built-in Windows remote/management tools (RDP, Quick Assist, Remote Assistance, Computer Management, Event Viewer, Services).
- **Microsoft 365**: curated admin portal shortcuts and copy-ready PowerShell connection snippets (Graph, Exchange Online, Teams).
- **Portable Tools**: one-click catalog of built-in Windows admin utilities (Task Manager, Registry Editor, Device Manager, Event Viewer, and more).

## Phase 2 implemented

- **Network module**: adapter list (IP/gateway/DNS/speed), ping, DNS lookup, traceroute (live hop streaming), and concurrent TCP port scan with well-known service hints.
- **Winget module**: detects winget availability, lists installed packages, checks available upgrades, searches the catalog, and performs one-click upgrade of a selected package or all packages.
- **Security module**: one-click baseline scan covering firewall profiles, local administrators, shared folders, auto-start services, BitLocker status, UAC, Remote Desktop, and the Guest account.
- **Sysinternals module**: catalog of common tools with local detection, on-demand download from live.sysinternals.com (respects Offline Mode), launch, and tools-folder access.
- **AI Assistant module**: fully offline, rule-based troubleshooting playbooks plus a PowerShell command generator. Optionally connect **Google Gemini** for online answers — paste a free API key, activate it, and the key is stored encrypted with Windows DPAPI (never plain text). Respects Offline Mode; falls back to local suggestions if Gemini is unavailable.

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

