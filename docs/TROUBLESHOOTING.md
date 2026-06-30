# SysAdminX Troubleshooting

## App shows admin warning

This is expected when launched as a standard user. Click **Relaunch as Admin** for complete SMART, Windows Update, and protected WMI diagnostics.

## Pending Windows Updates shows Unknown

Possible causes:

- Windows Update service disabled
- Windows Update COM provider blocked by policy
- Running without enough privileges
- Query timed out

The warning appears in Windows Health and the Live Diagnostics report.

## SMART health is Unknown

Some NVMe/SSD/vendor drivers do not expose SMART data through WMI. SysAdminX falls back to `Win32_DiskDrive.Status`, but detailed SMART attributes may remain unavailable.

## Reports or logs are not next to the EXE

If the executable folder is read-only, SysAdminX falls back to:

```text
%TEMP%\SysAdminX\Reports
%TEMP%\SysAdminX\Logs
```

Use Settings to see the active paths.

## Offline Mode skips network diagnostics

If Offline Mode and **Skip Network Diagnostics in Offline Mode** are enabled, ping and DNS checks are marked as Skipped.
