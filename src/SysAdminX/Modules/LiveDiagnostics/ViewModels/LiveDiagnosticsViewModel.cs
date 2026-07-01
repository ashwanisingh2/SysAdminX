using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using SysAdminX.Core;
using SysAdminX.Models;
using SysAdminX.Services;

namespace SysAdminX.Modules.LiveDiagnostics.ViewModels;

public sealed class LiveDiagnosticsViewModel : ObservableObject, IModuleMetadata
{
    private readonly LiveDiagnosticsService _diagnosticsService;
    private readonly PdfReportWriter _pdfReportWriter;
    private readonly string _reportsDirectory;
    private readonly RollingFileLogger _logger;
    private bool _isRunning;
    private string _statusMessage = "Ready to run a full diagnostic check.";
    private string _lastReportPath = "No report generated yet.";
    private string _lastPdfPath = "No PDF exported yet.";
    private DiagnosticReport? _lastReport;

    public LiveDiagnosticsViewModel(LiveDiagnosticsService diagnosticsService, PdfReportWriter pdfReportWriter, string reportsDirectory, RollingFileLogger logger)
    {
        _diagnosticsService = diagnosticsService;
        _pdfReportWriter = pdfReportWriter;
        _reportsDirectory = reportsDirectory;
        _logger = logger;
        Results = [];
        RunDiagnosticsCommand = new AsyncRelayCommand(RunDiagnosticsAsync, () => !IsRunning);
        OpenHtmlReportCommand = new RelayCommand(OpenHtmlReport, () => File.Exists(_lastReport?.HtmlReportPath));
        ExportPdfCommand = new RelayCommand(ExportPdf, () => _lastReport is not null && !IsRunning);
        OpenPdfReportCommand = new RelayCommand(OpenPdfReport, () => File.Exists(_lastReport?.PdfReportPath));
        OpenReportsFolderCommand = new RelayCommand(OpenReportsFolder, () => Directory.Exists(_reportsDirectory));
    }

    public ObservableCollection<DiagnosticResult> Results { get; }
    public AsyncRelayCommand RunDiagnosticsCommand { get; }
    public RelayCommand OpenHtmlReportCommand { get; }
    public RelayCommand ExportPdfCommand { get; }
    public RelayCommand OpenPdfReportCommand { get; }
    public RelayCommand OpenReportsFolderCommand { get; }

    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                RunDiagnosticsCommand.RaiseCanExecuteChanged();
                ExportPdfCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string LastReportPath
    {
        get => _lastReportPath;
        private set => SetProperty(ref _lastReportPath, value);
    }

    public string LastPdfPath
    {
        get => _lastPdfPath;
        private set => SetProperty(ref _lastPdfPath, value);
    }

    private async Task RunDiagnosticsAsync()
    {
        try
        {
            IsRunning = true;
            StatusMessage = "Running Windows Health, network, DNS, and disk checks...";
            Results.Clear();

            _lastReport = await _diagnosticsService.RunAsync();
            foreach (var result in _lastReport.Results)
                Results.Add(result);

            LastReportPath = _lastReport.HtmlReportPath ?? "Report path unavailable.";
            LastPdfPath = "PDF not exported for this run yet.";
            StatusMessage = "Diagnostics complete. HTML report saved next to the executable under Reports.";
            _logger.Info("Live Diagnostics UI run completed.");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Diagnostics failed: {ex.Message}";
            _logger.Error("Live Diagnostics UI run failed.", ex);
        }
        finally
        {
            IsRunning = false;
            OpenHtmlReportCommand.RaiseCanExecuteChanged();
            ExportPdfCommand.RaiseCanExecuteChanged();
            OpenPdfReportCommand.RaiseCanExecuteChanged();
        }
    }

    private void ExportPdf()
    {
        if (_lastReport is null)
            return;

        try
        {
            _lastReport.PdfReportPath = _pdfReportWriter.WritePdf(_lastReport);
            LastPdfPath = _lastReport.PdfReportPath;
            StatusMessage = "PDF export complete.";
            OpenPdfReportCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            StatusMessage = $"PDF export failed: {ex.Message}";
            _logger.Error("PDF export failed.", ex);
        }
    }

    private void OpenReportsFolder()
    {
        OpenPath(_reportsDirectory);
    }

    private void OpenHtmlReport()
    {
        if (_lastReport?.HtmlReportPath is { } path)
            OpenPath(path);
    }

    private void OpenPdfReport()
    {
        if (_lastReport?.PdfReportPath is { } path)
            OpenPath(path);
    }

    private void OpenPath(string path)
    {
        try
        {
            if (!File.Exists(path) && !Directory.Exists(path))
                return;

            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            _logger.Info($"Opened report: {path}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not open report: {ex.Message}";
            _logger.Error("Could not open report.", ex);
        }
    }

    public string Id => "LiveDiagnostics";
    public string Title => "LiveDiagnostics";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "LiveDiagnostics module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
