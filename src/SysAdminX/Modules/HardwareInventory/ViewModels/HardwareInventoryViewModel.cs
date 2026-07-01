using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.HardwareInventory.ViewModels;

public sealed class HardwareInventoryViewModel : ObservableObject, IModuleMetadata
{
    private readonly HardwareInventoryService _service;
    private readonly CsvExportService _csvExport;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Loading hardware inventory...";

    public HardwareInventoryViewModel(HardwareInventoryService service, CsvExportService csvExport, RollingFileLogger logger)
    {
        _service = service;
        _csvExport = csvExport;
        _logger = logger;
        Items = [];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        ExportCsvCommand = new RelayCommand(ExportCsv, () => Items.Count > 0);
        _ = RefreshAsync();
    }

    public ObservableCollection<HardwareItem> Items { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand ExportCsvCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) RefreshCommand.RaiseCanExecuteChanged(); }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    private async Task RefreshAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Querying hardware via WMI...";
            var items = await _service.GetInventoryAsync();
            Items.Clear();
            foreach (var i in items) Items.Add(i);
            StatusMessage = $"Collected {Items.Count} hardware item(s).";
            ExportCsvCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex) { StatusMessage = $"Failed: {ex.Message}"; _logger.Error("Hardware inventory failed.", ex); }
        finally { IsBusy = false; }
    }

    private void ExportCsv()
    {
        var path = _csvExport.Export(Items, "HardwareInventory", ["Category", "Name", "Detail"]);
        StatusMessage = path is null ? "CSV export failed." : $"Exported to {path}";
        if (path is not null) _csvExport.OpenFile(path);
    }

    public string Id => "HardwareInventory";
    public string Title => "HardwareInventory";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "HardwareInventory module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
