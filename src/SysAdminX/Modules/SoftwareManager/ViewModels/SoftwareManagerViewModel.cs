using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.SoftwareManager.ViewModels;

public sealed class SoftwareManagerViewModel : ObservableObject, IModuleMetadata
{
    private readonly SoftwareManagerService _service;
    private readonly CsvExportService _csvExport;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Load installed software to begin.";
    private string _filterText = string.Empty;
    private InstalledProgram? _selectedProgram;
    private ICollectionView? _view;

    public SoftwareManagerViewModel(SoftwareManagerService service, CsvExportService csvExport, RollingFileLogger logger)
    {
        _service = service;
        _csvExport = csvExport;
        _logger = logger;
        Programs = [];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        UninstallCommand = new RelayCommand(Uninstall, () => SelectedProgram is { CanUninstall: true });
        ExportCsvCommand = new RelayCommand(ExportCsv, () => Programs.Count > 0);
        _ = RefreshAsync();
    }

    public ObservableCollection<InstalledProgram> Programs { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand UninstallCommand { get; }
    public RelayCommand ExportCsvCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) RefreshCommand.RaiseCanExecuteChanged(); }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public string FilterText
    {
        get => _filterText;
        set { if (SetProperty(ref _filterText, value)) _view?.Refresh(); }
    }

    public InstalledProgram? SelectedProgram
    {
        get => _selectedProgram;
        set { if (SetProperty(ref _selectedProgram, value)) UninstallCommand.RaiseCanExecuteChanged(); }
    }

    private async Task RefreshAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Reading installed software from the registry...";
            var programs = await _service.GetInstalledProgramsAsync();
            Programs.Clear();
            foreach (var p in programs) Programs.Add(p);

            _view = CollectionViewSource.GetDefaultView(Programs);
            _view.Filter = FilterPredicate;

            StatusMessage = $"Found {Programs.Count} installed program(s).";
            ExportCsvCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed: {ex.Message}";
            _logger.Error("SoftwareManager refresh failed.", ex);
        }
        finally { IsBusy = false; }
    }

    private bool FilterPredicate(object obj)
    {
        if (string.IsNullOrWhiteSpace(FilterText)) return true;
        if (obj is not InstalledProgram p) return false;
        return p.Name.Contains(FilterText, StringComparison.OrdinalIgnoreCase)
               || p.Publisher.Contains(FilterText, StringComparison.OrdinalIgnoreCase);
    }

    private void Uninstall()
    {
        if (SelectedProgram is null) return;
        StatusMessage = _service.Uninstall(SelectedProgram)
            ? $"Launched uninstaller for {SelectedProgram.Name}. Follow its prompts, then refresh."
            : $"Could not start uninstaller for {SelectedProgram.Name}.";
    }

    private void ExportCsv()
    {
        var path = _csvExport.Export(Programs, "InstalledSoftware",
            ["Name", "Version", "Publisher", "SizeDisplay", "InstallDate"]);
        StatusMessage = path is null
            ? "CSV export failed. Check logs."
            : $"Exported {Programs.Count} program(s) to {path}";
        if (path is not null) _csvExport.OpenFile(path);
    }

    public string Id => "SoftwareManager";
    public string Title => "SoftwareManager";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "SoftwareManager module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
