using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.DriverManager.ViewModels
{
    public class DriverInfo : ObservableObject
    {
        public string PublishedName { get; set; } = string.Empty;
        public string OriginalName { get; set; } = string.Empty;
        public string ProviderName { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string DriverVersion { get; set; } = string.Empty;
        public string SignerName { get; set; } = string.Empty;
    }

    public class DriverManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "drivers";
        public string Title => "Driver Manager";
        public string IconGlyph => "\uE946";
        public string Category => "Management";
        public string Description => "View installed third-party drivers.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 60;
        public RiskLevel Risk => RiskLevel.Low;

        public ObservableCollection<DriverInfo> Drivers { get; } = new ObservableCollection<DriverInfo>();

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public ICommand RefreshCommand { get; }

        public DriverManagerViewModel()
        {
            RefreshCommand = new AsyncRelayCommand(LoadDriversAsync);
            _ = LoadDriversAsync();
        }

        private async Task LoadDriversAsync()
        {
            if (IsLoading) return;
            IsLoading = true;
            Drivers.Clear();

            var newDrivers = await Task.Run(() =>
            {
                var list = new System.Collections.Generic.List<DriverInfo>();
                try
                {
                    var processInfo = new ProcessStartInfo
                    {
                        FileName = "pnputil.exe",
                        Arguments = "/enum-drivers",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };

                    using var process = Process.Start(processInfo);
                    if (process != null)
                    {
                        string output = process.StandardOutput.ReadToEnd();
                        process.WaitForExit();

                        var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                        
                        DriverInfo? currentDriver = null;

                        foreach (var line in lines)
                        {
                            if (line.Contains("Published Name:"))
                            {
                                if (currentDriver != null)
                                {
                                    list.Add(currentDriver);
                                }
                                currentDriver = new DriverInfo();
                                currentDriver.PublishedName = GetValue(line, "Published Name:");
                            }
                            else if (currentDriver != null)
                            {
                                if (line.Contains("Original Name:")) currentDriver.OriginalName = GetValue(line, "Original Name:");
                                else if (line.Contains("Provider Name:")) currentDriver.ProviderName = GetValue(line, "Provider Name:");
                                else if (line.Contains("Class Name:")) currentDriver.ClassName = GetValue(line, "Class Name:");
                                else if (line.Contains("Driver Version:")) currentDriver.DriverVersion = GetValue(line, "Driver Version:");
                                else if (line.Contains("Signer Name:")) currentDriver.SignerName = GetValue(line, "Signer Name:");
                            }
                        }
                        if (currentDriver != null)
                        {
                            list.Add(currentDriver);
                        }
                    }
                }
                catch
                {
                    // Ignore errors for now
                }
                return list;
            });

            foreach (var driver in newDrivers)
            {
                Drivers.Add(driver);
            }

            IsLoading = false;
        }

        private string GetValue(string line, string key)
        {
            int idx = line.IndexOf(key, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                return line.Substring(idx + key.Length).Trim();
            }
            return string.Empty;
        }
    }
}
