# Roadmap

## Completed

### Phase 1 — Core
- App shell, MVVM, portable single-file EXE.
- Windows Health (live WMI: CPU/RAM/disk/startup/OS/uptime/updates).
- Live Diagnostics (health + ping + DNS + SMART + HTML/PDF report).
- Settings (Offline Mode, dark/light theme, language stub), rolling logs.

### Phase 2 — Tooling modules
- Network (adapters, ping, DNS, traceroute, port scan).
- Winget (installed, upgrades, search, upgrade — robust output parser).
- Security (firewall, admins, shares, services, BitLocker, UAC, RDP, Guest).
- Sysinternals (local detect, on-demand download, launch).
- AI Assistant (offline rule-based + PowerShell command generator).

### Phase 3 — Admin modules
- Software Manager (registry inventory + uninstall + CSV export).
- Backup (files or timestamped ZIP, progress + cancel).
- Monitoring (live CPU/RAM/disk via performance counters + history).
- Active Directory (domain/forest/DC + user/group/computer search).
- Remote Support (built-in Windows remote tool launcher).
- Microsoft 365 (admin portal shortcuts + PowerShell snippets).
- Portable Tools (built-in Windows admin utility launcher).

### Phase 4 — Enhancements
- Online AI: Google Gemini (encrypted key via DPAPI) and Ollama (local, no key),
  selectable provider with offline fallback.
- CSV export in Software Manager, Winget, and Security.
- Global module search in the sidebar.
- Self-signed code-signing pipeline (scripts\sign-selfsigned.ps1).
- Unit tests: winget parser, CSV export, formatting, report writers.

## Remaining candidates

- Real code-signing certificate (OV/EV) for Smart App Control / public trust.
- Plugin system for dropping in new modules without a rebuild.
- Full Hindi localization (currently a stub).
- Auto-update check against GitHub releases (Offline Mode aware).
- Trimmed / framework-dependent build to shrink the EXE.
- Microsoft 365 / Active Directory: optional live sign-in (MSAL / secure LDAP).
- Monitoring: persisted history and network throughput graph.
