# SysAdminX Backtest Report

Date: 2026-06-30
Environment available here: Linux sandbox without .NET SDK and without Windows/WPF runtime.

Because WPF and `System.Management` diagnostics require Windows, a real compile/runtime test must be executed on a Windows machine with the .NET 8 SDK. I still performed local implementation backtest passes covering static structure, XML/XAML validity, wiring consistency, and known WPF/.NET pitfalls.

## Static backtest performed here

- Parsed all XAML files as XML successfully.
- Parsed `SysAdminX.csproj`, test project, and `app.manifest` successfully.
- Ran raw brace-balance checks over all `.cs` files after edits.
- Checked constructor wiring for services/viewmodels after production hardening.
- Checked Reporting module and App.xaml DataTemplate wiring.
- Checked admin elevation command wiring.
- Checked reports/logs/settings path fallback logic by code review.
- Repackaged the deliverable zip.

## Production hardening added

- Separate folders and ViewModels for all requested modules.
- Functional Reporting module for report catalog management.
- Administrator detection and one-click relaunch-as-admin.
- App manifest:
  - `asInvoker` portable launch mode
  - Per-monitor V2 DPI awareness
  - long path awareness
  - Windows 10/11 compatibility GUID
- Application icon placeholder.
- Reports folder button in Live Diagnostics.
- Settings maintenance buttons for logs/reports/settings.
- About/version/runtime/admin/path information.
- Fail-safe logger with temp fallback path.
- Report writer temp fallback path.
- Settings file temp fallback path.
- Windows Health provider warnings collection and UI display.
- Health provider warnings included in Live Diagnostics reports.
- WMI/COM checks wrapped with practical timeouts.
- Windows Update COM object cleanup.
- Offline Mode can skip network diagnostics.
- Windows Health live timer starts/stops with view lifecycle.
- Global exception logging.
- Unit tests for formatting and report writers.
- GitHub Actions Windows build/test/publish workflow.
- Code-signing script placeholder.

## Required Windows-side validation

Run this on Windows 10/11 with .NET 8 SDK:

```powershell
cd SysAdminX
.\scripts\backtest-local.ps1
```

Recommended manual runtime checks:

1. App opens in dark mode.
2. Sidebar navigation switches all modules.
3. Non-admin banner appears when not elevated.
4. Relaunch-as-admin starts a UAC prompt.
5. Windows Health values refresh every 3 seconds while the view is open.
6. Windows Health timer stops when navigating away and restarts when returning.
7. Live Diagnostics creates an HTML report.
8. PDF export creates a PDF.
9. Reporting module lists and opens/deletes reports.
10. Settings persist to `SysAdminX.settings.json` or temp fallback.
11. Logs roll under `Logs` or temp fallback.
12. Offline Mode skip option marks network checks as Skipped.

## Known environment-dependent checks

These may show Warn/Unknown depending on hardware, Windows policy, network, or privileges:

- Pending Windows Update count via Windows Update COM API.
- SMART predict-failure status via WMI `root\wmi` provider.
- ICMP ping if firewall/policy blocks ping.
- DNS if offline or corporate DNS blocks the test host.
