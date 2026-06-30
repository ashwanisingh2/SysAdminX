# SysAdminX Project Structure

```text
SysAdminX/
├─ SysAdminX.sln
├─ README.md
├─ PROJECT_STRUCTURE.md
├─ BACKTEST_REPORT.md
├─ CHANGELOG.md
├─ ROADMAP.md
├─ .github/workflows/windows-build.yml
├─ docs/
│  ├─ BUILD_WINDOWS.md
│  └─ TROUBLESHOOTING.md
├─ scripts/
│  ├─ backtest-local.ps1
│  ├─ publish-win-x64.ps1
│  └─ sign.ps1
├─ tests/
│  └─ SysAdminX.Tests/
│     ├─ SysAdminX.Tests.csproj
│     ├─ FormattingTests.cs
│     └─ ReportWriterTests.cs
└─ src/
   └─ SysAdminX/
      ├─ SysAdminX.csproj
      ├─ app.manifest
      ├─ App.xaml / App.xaml.cs
      ├─ MainWindow.xaml / MainWindow.xaml.cs
      ├─ Assets/SysAdminX.ico
      ├─ Core/
      ├─ Models/
      │  ├─ AppSettings.cs
      │  ├─ DiagnosticReport.cs
      │  ├─ DiagnosticResult.cs
      │  ├─ DiskSmartStatus.cs
      │  ├─ DriveHealthInfo.cs
      │  ├─ HealthSnapshot.cs
      │  ├─ ModuleDefinition.cs
      │  ├─ ReportFileInfo.cs
      │  └─ StartupAppInfo.cs
      ├─ Services/
      │  ├─ AdminPrivilegeService.cs
      │  ├─ AppThemeService.cs
      │  ├─ DiagnosticsReportWriter.cs
      │  ├─ DiskHealthService.cs
      │  ├─ LiveDiagnosticsService.cs
      │  ├─ PdfReportWriter.cs
      │  ├─ ReportCatalogService.cs
      │  ├─ RollingFileLogger.cs
      │  ├─ SettingsService.cs
      │  ├─ WindowsHealthService.cs
      │  └─ WindowChromeService.cs
      ├─ Styles/ThemeResources.xaml
      ├─ ViewModels/ShellViewModel.cs
      └─ Modules/
         ├─ WindowsHealth/       # real Phase 1 module
         ├─ LiveDiagnostics/     # real Phase 1 module
         ├─ Reporting/           # functional report catalog
         ├─ Settings/            # real settings/about/maintenance
         ├─ Placeholders/        # shared placeholder view/base
         ├─ Network/
         ├─ ActiveDirectory/
         ├─ Microsoft365/
         ├─ SoftwareManager/
         ├─ Backup/
         ├─ Monitoring/
         ├─ Security/
         ├─ AiAssistant/
         ├─ Sysinternals/
         ├─ Winget/
         ├─ PortableTools/
         └─ RemoteSupport/
```

Each requested module has its own folder and ViewModel namespace. Placeholder modules currently inherit from `PlaceholderModuleViewModel` and render through the shared placeholder view. Phase 2 can replace any module's ViewModel/View without changing shell core.
