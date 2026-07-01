# Changelog

## [2.0.0] - 2026-07-01
### Added
- Mega architecture refactor to use Microsoft.Extensions.DependencyInjection.
- Extracted 26 new modules (Dashboard, Services, Events, Settings, etc.).
- IAdminCommand bus for safe execution + rollback of destructive actions.
- SQLite InventoryCache for historical data.
- CredentialVault using DPAPI.
- Support for 150 PowerShell runbooks.
- Fluent styles + Dark/Light/HighContrast theming.
- Command Palette (Ctrl+K) quick actions.
- Fleet viewer and RMM Export.
- Complete localization stubbing (Strings.hi.resx).
- Plugin SDK (IExternalModule).

## [1.5.0] - Staged
### Changed
- Prepared infrastructure for v2 rollout.

## [1.4.0] - Staged
### Added
- Base cross-cutting concerns for upcoming mega refactor.

## [1.3.0] - Staged
### Fixed
- Stabilized Windows WMI queries.

## [1.2.0] - Staged
### Added
- Minor additions to existing 22 modules.

# Changelog

## 1.0.0-phase1

- Portable WPF/.NET 8 shell with Fluent-inspired dark UI.
- Real Windows Health module.
- Real Live Diagnostics module with HTML/PDF reporting.
- Functional Reporting module for report catalog management.
- Settings, theme, offline mode, paths, cleanup commands, and About information.
- Rolling fail-safe logging.
- Admin detection and relaunch-as-admin.
- App manifest, app icon, build/publish/sign scripts, tests, and CI workflow.

