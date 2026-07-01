# SysAdminX Roadmap

## Shipped (v1.0.0)

### Core
- App shell, MVVM, portable single-file EXE, dark/light Fluent UI, rolling logs.
- Windows Health (live WMI: CPU/RAM/disk/startup/OS/uptime/updates).
- Live Diagnostics (health + ping + DNS + SMART + HTML/PDF report).
- Settings (Offline Mode, theme, language stub).

### Tooling modules
- Network (adapters, ping, DNS, traceroute, port scan).
- Winget (installed, upgrades, search, upgrade — robust parser).
- Security (firewall, admins, shares, services, BitLocker, UAC, RDP, Guest).
- Sysinternals (local detect, on-demand download, launch).
- Software Manager (registry inventory + uninstall + CSV export).
- Backup (files or timestamped ZIP, progress + cancel).
- Monitoring (live CPU/RAM/disk via performance counters + history).
- Active Directory, Remote Support, Microsoft 365, Portable Tools.

### AI
- Offline rule-based assistant + PowerShell command generator.
- Optional Google Gemini (DPAPI-encrypted key) and local Ollama, offline fallback.

### Quality
- CSV export (Software/Winget/Security), sidebar module search.
- Self-signed signing script. Unit tests (13 passing). GitHub Actions CI.

---

## Planned modules (risk-ordered)

Each destructive feature must: preview first, back up before change, protect
system files, verify authenticity (signatures/hashes), log every action, and
offer rollback. No deletion or system change without explicit confirmation.

### Sprint A — System Cleanup (low risk with guardrails)
- Scan & preview reclaimable space: temp files, browser caches, Recycle Bin,
  Windows Update cache, thumbnails.
- Large-file finder (read-only report).
- Deletion gated behind explicit per-category confirmation; protected paths
  are never touched; quarantine option before permanent delete.

### Sprint B — Performance Tools (mostly read-only)
- Startup Manager (list; enable/disable with registry backup + log).
- Process monitor (read-only, top CPU/RAM, end task with confirmation).
- Boot-time analyzer (read Event Log diagnostics).
- Memory "cleaner" (working-set trim — informational, non-destructive).

### Sprint C — Software Update
- GitHub-release + Winget update checker (already have Winget core).
- App auto-updater for SysAdminX itself (Offline Mode aware).

### Sprint D — Driver tools (highest risk — build last, most safeguards)
- Driver scanner (WMI, read-only inventory + outdated detection).
- Driver backup before any change.
- Install ONLY signed drivers, with rollback and admin confirmation.
- INF/hash verification; never install from untrusted sources.

### Cross-cutting
- Registry-change helper: always export a .reg backup first, log changes.
- Optional VirusTotal / signature verification for downloaded installers.
- Full Hindi localization (currently a stub).
- Trimmed / framework-dependent build to shrink the EXE.
- Real OV/EV code-signing certificate (for Smart App Control / public trust).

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
