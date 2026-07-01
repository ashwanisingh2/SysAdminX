using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Models;
using SysAdminX.Services;

namespace SysAdminX.Modules.Reporting.ViewModels;

public sealed class ReportingViewModel : ObservableObject, IModuleMetadata
{
    private readonly ReportCatalogService _catalogService;
    private readonly RollingFileLogger _logger;
    private ReportFileInfo? _selectedReport;
    private string _statusMessage = "Ready.";

    public ReportingViewModel(ReportCatalogService catalogService, RollingFileLogger logger)
    {
        _catalogService = catalogService;
        _logger = logger;
        Reports = [];
        RefreshCommand = new RelayCommand(Refresh);
        OpenSelectedCommand = new RelayCommand(OpenSelected, () => SelectedReport is not null);
        DeleteSelectedCommand = new RelayCommand(DeleteSelected, () => SelectedReport is not null);
        OpenReportsFolderCommand = new RelayCommand(OpenReportsFolder);
        Refresh();
    }

    public ObservableCollection<ReportFileInfo> Reports { get; }
    public RelayCommand RefreshCommand { get; }
    public RelayCommand OpenSelectedCommand { get; }
    public RelayCommand DeleteSelectedCommand { get; }
    public RelayCommand OpenReportsFolderCommand { get; }

    public string ReportsDirectory => _catalogService.ReportsDirectory;

    public ReportFileInfo? SelectedReport
    {
        get => _selectedReport;
        set
        {
            if (SetProperty(ref _selectedReport, value))
            {
                OpenSelectedCommand.RaiseCanExecuteChanged();
                DeleteSelectedCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private void Refresh()
    {
        Reports.Clear();
        foreach (var report in _catalogService.GetReports())
            Reports.Add(report);

        StatusMessage = Reports.Count == 0
            ? "No diagnostic reports found yet. Run Live Diagnostics first."
            : $"Loaded {Reports.Count} report file(s).";
        _logger.Info("Reporting catalog refreshed.");
    }

    private void OpenSelected()
    {
        var opened = _catalogService.OpenReport(SelectedReport);
        StatusMessage = SelectedReport is null
            ? "No report selected."
            : opened ? $"Opened {SelectedReport.FileName}." : $"Could not open {SelectedReport.FileName}. Check logs.";
    }

    private void DeleteSelected()
    {
        if (SelectedReport is null)
            return;

        var name = SelectedReport.FileName;
        if (_catalogService.DeleteReport(SelectedReport))
        {
            Reports.Remove(SelectedReport);
            SelectedReport = null;
            StatusMessage = $"Deleted {name}.";
        }
        else
        {
            StatusMessage = $"Could not delete {name}. Check permissions or logs.";
        }
    }

    private void OpenReportsFolder()
    {
        if (!_catalogService.OpenFolder())
            StatusMessage = "Could not open Reports folder. Check logs.";
    }

    public string Id => "Reporting";
    public string Title => "Reporting";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Reporting module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
