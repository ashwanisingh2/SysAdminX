using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.Windows;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.SystemCleanup.ViewModels;

public sealed class SystemCleanupViewModel : ObservableObject, IModuleMetadata
{
    private readonly CleanupService _service;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Scan to see how much space you can safely reclaim. Nothing is deleted until you confirm.";
    private string _totalReclaimable = "--";
    private CancellationTokenSource? _cts;

    public SystemCleanupViewModel(CleanupService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Categories = [];
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsBusy);
        CleanCommand = new AsyncRelayCommand(CleanAsync, () => !IsBusy && Categories.Any(c => c.IsSelected && c.TotalBytes > 0));
        CancelCommand = new RelayCommand(() => _cts?.Cancel(), () => IsBusy);
    }

    public ObservableCollection<CleanupCategory> Categories { get; }
    public AsyncRelayCommand ScanCommand { get; }
    public AsyncRelayCommand CleanCommand { get; }
    public RelayCommand CancelCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                ScanCommand.RaiseCanExecuteChanged();
                CleanCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string TotalReclaimable { get => _totalReclaimable; private set => SetProperty(ref _totalReclaimable, value); }

    private async Task ScanAsync()
    {
        try
        {
            IsBusy = true;
            _cts = new CancellationTokenSource();
            StatusMessage = "Scanning for reclaimable space...";
            Categories.Clear();

            var results = await _service.ScanAsync(_cts.Token);
            foreach (var c in results) Categories.Add(c);

            var total = results.Sum(c => c.TotalBytes);
            TotalReclaimable = FormatBytes(total);
            StatusMessage = $"Scan complete. Up to {TotalReclaimable} reclaimable across {results.Count} categories. Review, then clean.";
            CleanCommand.RaiseCanExecuteChanged();
        }
        catch (OperationCanceledException) { StatusMessage = "Scan cancelled."; }
        catch (Exception ex) { StatusMessage = $"Scan failed: {ex.Message}"; _logger.Error("Cleanup scan failed.", ex); }
        finally { IsBusy = false; _cts?.Dispose(); _cts = null; }
    }

    private async Task CleanAsync()
    {
        var selected = Categories.Where(c => c.IsSelected && c.TotalBytes > 0).ToList();
        if (selected.Count == 0)
        {
            StatusMessage = "Select at least one category with data to clean.";
            return;
        }

        var total = FormatBytes(selected.Sum(c => c.TotalBytes));
        var names = string.Join("\n  • ", selected.Select(c => $"{c.Name} ({c.SizeDisplay})"));
        var confirm = MessageBox.Show(
            $"Permanently delete files from these categories?\n\n  • {names}\n\nEstimated space freed: {total}\n\nSystem files are never touched, and files in use are skipped. This cannot be undone.",
            "Confirm Cleanup",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes)
        {
            StatusMessage = "Cleanup cancelled. Nothing was deleted.";
            return;
        }

        try
        {
            IsBusy = true;
            _cts = new CancellationTokenSource();
            var progress = new Progress<string>(m => StatusMessage = m);
            var result = await _service.CleanAsync(selected, confirmed: true, progress, _cts.Token);
            StatusMessage = result.Message;
            // Re-scan to refresh sizes.
            if (result.Success) await RefreshAfterCleanAsync();
        }
        catch (OperationCanceledException) { StatusMessage = "Cleanup cancelled."; }
        catch (Exception ex) { StatusMessage = $"Cleanup failed: {ex.Message}"; _logger.Error("Cleanup failed.", ex); }
        finally { IsBusy = false; _cts?.Dispose(); _cts = null; }
    }

    private async Task RefreshAfterCleanAsync()
    {
        try
        {
            var results = await _service.ScanAsync();
            Categories.Clear();
            foreach (var c in results) Categories.Add(c);
            TotalReclaimable = FormatBytes(results.Sum(c => c.TotalBytes));
        }
        catch { /* non-fatal */ }
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes; var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:0.##} {units[unit]}";
    }

    public string Id => "SystemCleanup";
    public string Title => "SystemCleanup";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "SystemCleanup module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
