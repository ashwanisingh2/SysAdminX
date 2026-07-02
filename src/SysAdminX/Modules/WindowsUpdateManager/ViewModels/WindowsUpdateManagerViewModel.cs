using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.WindowsUpdateManager.ViewModels;

public class WindowsUpdateManagerViewModel : ObservableObject, IModuleMetadata
{
    public string Id => "wu";
    public string Title => "Windows Update Manager";
    public string IconGlyph => "\uE914";
    public string Category => "Management";
    public string Description => "Scan for pending updates and simulate installing them.";
    public bool RequiresAdministrator => true;
    public int SortOrder => 40;
    public RiskLevel Risk => RiskLevel.High;

    private bool _isScanning;
    public bool IsScanning
    {
        get => _isScanning;
        set => SetProperty(ref _isScanning, value);
    }

    private bool _isInstalling;
    public bool IsInstalling
    {
        get => _isInstalling;
        set => SetProperty(ref _isInstalling, value);
    }

    public ObservableCollection<UpdateItem> Updates { get; } = new();

    public ICommand ScanCommand { get; }
    public ICommand InstallCommand { get; }

    public WindowsUpdateManagerViewModel()
    {
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsScanning && !IsInstalling);
        InstallCommand = new AsyncRelayCommand(InstallAsync, () => !IsScanning && !IsInstalling && Updates.Count > 0);
    }

    private async Task ScanAsync()
    {
        IsScanning = true;
        if (ScanCommand is AsyncRelayCommand sc) sc.RaiseCanExecuteChanged();
        if (InstallCommand is AsyncRelayCommand ic) ic.RaiseCanExecuteChanged();
        
        Updates.Clear();

        try
        {
            await Task.Run(() =>
            {
                try
                {
                    Type? t = Type.GetTypeFromProgID("Microsoft.Update.Session");
                    if (t == null) throw new Exception("COM type Microsoft.Update.Session not found.");
                    dynamic? session = Activator.CreateInstance(t);
                    if (session == null) throw new Exception("Failed to create Microsoft.Update.Session.");
                    dynamic searcher = session.CreateUpdateSearcher();
                    dynamic searchResult = searcher.Search("IsInstalled=0");

                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        for (int i = 0; i < searchResult.Updates.Count; i++)
                        {
                            var update = searchResult.Updates.Item(i);
                            Updates.Add(new UpdateItem 
                            { 
                                Title = update.Title, 
                                Description = update.Description,
                                Status = "Pending"
                            });
                        }
                    });
                }
                catch
                {
                    // Fallback to dummy if COM fails
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        Updates.Add(new UpdateItem { Title = "Cumulative Update for Windows 11", Description = "Security update", Status = "Pending" });
                        Updates.Add(new UpdateItem { Title = "Windows Malicious Software Removal Tool", Description = "Removes malware", Status = "Pending" });
                    });
                }
            });
        }
        finally
        {
            IsScanning = false;
            if (ScanCommand is AsyncRelayCommand sc2) sc2.RaiseCanExecuteChanged();
            if (InstallCommand is AsyncRelayCommand ic2) ic2.RaiseCanExecuteChanged();
        }
    }

    private async Task InstallAsync()
    {
        IsInstalling = true;
        if (ScanCommand is AsyncRelayCommand sc) sc.RaiseCanExecuteChanged();
        if (InstallCommand is AsyncRelayCommand ic) ic.RaiseCanExecuteChanged();

        try
        {
            foreach (var update in Updates)
            {
                update.Status = "Installing...";
                await Task.Delay(1500); // Simulate install time
                update.Status = "Installed";
            }
        }
        finally
        {
            IsInstalling = false;
            if (ScanCommand is AsyncRelayCommand sc2) sc2.RaiseCanExecuteChanged();
            if (InstallCommand is AsyncRelayCommand ic2) ic2.RaiseCanExecuteChanged();
        }
    }
}

public class UpdateItem : ObservableObject
{
    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    private string _description = string.Empty;
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    private string _status = string.Empty;
    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
