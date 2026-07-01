using SysAdminX.Core;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Backup.ViewModels;

public sealed class BackupViewModel : ObservableObject, IModuleMetadata
{
    private readonly BackupService _service;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _sourceFolder = string.Empty;
    private string _destinationFolder = string.Empty;
    private bool _compress = true;
    private string _statusMessage = "Choose a source and destination folder, then run the backup.";
    private string _lastOutputPath = "--";
    private CancellationTokenSource? _cts;

    public BackupViewModel(BackupService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        BrowseSourceCommand = new RelayCommand(BrowseSource);
        BrowseDestinationCommand = new RelayCommand(BrowseDestination);
        RunBackupCommand = new AsyncRelayCommand(RunBackupAsync, () => !IsBusy);
        CancelCommand = new RelayCommand(Cancel, () => IsBusy);
        OpenOutputCommand = new RelayCommand(OpenOutput, () => Directory.Exists(_lastOutputPath) || File.Exists(_lastOutputPath));
    }

    public RelayCommand BrowseSourceCommand { get; }
    public RelayCommand BrowseDestinationCommand { get; }
    public AsyncRelayCommand RunBackupCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand OpenOutputCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RunBackupCommand.RaiseCanExecuteChanged();
                CancelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string SourceFolder { get => _sourceFolder; set => SetProperty(ref _sourceFolder, value); }
    public string DestinationFolder { get => _destinationFolder; set => SetProperty(ref _destinationFolder, value); }
    public bool Compress { get => _compress; set => SetProperty(ref _compress, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string LastOutputPath { get => _lastOutputPath; private set => SetProperty(ref _lastOutputPath, value); }

    private void BrowseSource()
    {
        var dialog = new OpenFolderDialog { Title = "Select folder to back up" };
        if (dialog.ShowDialog() == true)
            SourceFolder = dialog.FolderName;
    }

    private void BrowseDestination()
    {
        var dialog = new OpenFolderDialog { Title = "Select backup destination" };
        if (dialog.ShowDialog() == true)
            DestinationFolder = dialog.FolderName;
    }

    private async Task RunBackupAsync()
    {
        try
        {
            IsBusy = true;
            _cts = new CancellationTokenSource();
            var progress = new Progress<BackupProgress>(p => StatusMessage = p.Message);
            var result = await _service.RunBackupAsync(SourceFolder, DestinationFolder, Compress, progress, _cts.Token);
            StatusMessage = result.Message;
            if (result.Success)
            {
                LastOutputPath = result.OutputPath;
                OpenOutputCommand.RaiseCanExecuteChanged();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Backup failed: {ex.Message}";
            _logger.Error("Backup run failed.", ex);
        }
        finally
        {
            IsBusy = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void Cancel() => _cts?.Cancel();

    private void OpenOutput()
    {
        try
        {
            var target = File.Exists(_lastOutputPath) ? Path.GetDirectoryName(_lastOutputPath) ?? _lastOutputPath : _lastOutputPath;
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex) { _logger.Error("Could not open backup output.", ex); }
    }

    public string Id => "Backup";
    public string Title => "Backup";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Backup module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
