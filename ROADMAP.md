# SysAdminX Roadmap

## Shipped (v2.0.0)

### Core Architecture
- App shell, MVVM strict, portable single-file EXE, dark/light Fluent UI, rolling logs.
- Reflection-based DI and auto-registration for ViewModels & Services.
- **Command Palette** (Ctrl+K) for global fast navigation across all modules.
- Zero telemetry, offline-first execution.

### Tooling modules (Fully Implemented & V2 Refactored)
- **Windows Health**: Live WMI (CPU/RAM/disk/startup/OS/uptime/updates).
- **Live Diagnostics**: Health + ping + DNS + SMART + HTML/PDF report.
- **Network**: Adapters, ping, DNS, traceroute, port scan.
- **Winget**: Installed, upgrades, search, upgrade — robust parser.
- **Security**: Firewall, admins, shares, services, BitLocker, UAC, RDP, Guest.
- **Sysinternals**: Local detect, on-demand download, launch.
- **Software Manager**: Registry inventory + uninstall + CSV export.
- **Backup**: Files or timestamped ZIP, progress + cancel.
- **Monitoring**: Live CPU/RAM/disk via performance counters + history.
- **DiskAnalyzer**: Scan drive, calculate folder sizes, duplicates.
- **WindowsUpdateManager**: Scan pending updates, COM-based check.
- **UserAccountsManager**: Local users & groups via AccountManagement.
- **RegistryTools**: Browse HKLM/HKCU keys and values safely.
- **ServicesManager**: List, start, stop, restart Windows services.
- **EventViewerAnalyzer**: Filter and analyze Windows event logs (Application, System, Security).
- **Firewall Manager**: Manage inbound/outbound rules via COM `HNetCfg.FwPolicy2`.
- **USB Control**: Read connected USB devices via WMI and enforce USB Storage policies via Registry.
- **Browser Hygiene**: Chrome, Edge, and Firefox cache scanning & cleanup.
- **Driver Manager**: List 3rd party drivers safely via `pnputil`.
- **Additional Tools**: Active Directory, Remote Support, Microsoft 365, Portable Tools, Settings.

### AI
- Offline rule-based assistant + PowerShell command generator.
- Optional Google Gemini (DPAPI-encrypted key) and local Ollama, offline fallback.

### Quality & Fixes
- 100% Zero-warning build (Duplicate Usings and Nullability issues resolved).
- CSV export for reporting modules.
- Crash fixes for Dependency Injection edge-cases.

---

## Planned (Enterprise Features)

The following modules represent complex enterprise-grade functionality. These are currently in the planning phase and require significant architectural considerations (remoting, agents, enterprise deployment):
- **Patch Management**: Enterprise-scale Windows Update orchestration and WSUS interaction.
- **Fleet Viewer**: Multi-machine overview, status aggregation, and remote querying.
- **Inventory RMM Export**: Structured inventory data export designed for integration with industry standard RMMs.
- **Remote PowerShell**: Secure remote shell execution (requires WinRM configuration and secure credential passing).
- **Support Bundle**: Automated zip of all system logs, crash dumps, and health reports for IT helpdesks.
- **Script Library**: Saving, editing, and executing custom PowerShell snippets securely.
- **Bandwidth Monitor**: Live network traffic analysis per-process using Performance Counters.

---

## Quality strategy
- Unit tests target 80%+ on parser/service logic (xUnit).
- Integration tests against real Windows APIs (mock external network calls).
- Manual UAT on Windows 10 & 11, fresh and heavily-used systems.
- Security: verify signatures/hashes, no telemetry, local-only data, DPAPI for secrets.

## Principles
- Reliability first — never brick a system; always offer rollback.
- Transparent & open source; no hidden telemetry.
- Clear feedback, progress, and helpful errors.
