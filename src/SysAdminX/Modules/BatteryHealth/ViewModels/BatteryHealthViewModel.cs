using System;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.BatteryHealth.ViewModels
{
    public class BatteryHealthViewModel : ObservableObject, IModuleMetadata
    {
        private string _status = "Click Refresh to read battery data.";
        private string _chargePercent = "--";
        private string _designedCapacity = "--";
        private string _fullChargeCapacity = "--";
        private string _wearLevel = "--";
        private string _powerState = "--";
        private bool _hasBattery;

        public BatteryHealthViewModel()
        {
            RefreshCommand = new RelayCommand(async () => await LoadAsync());
            GenerateReportCommand = new RelayCommand(GenerateReport);
            _ = LoadAsync();
        }

        public string Id => "battery";
        public string Title => "Battery Health";
        public string IconGlyph => "\uE83E";
        public string Category => "Diagnostics";
        public string Description => "Battery charge, capacity, and wear level.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 100;
        public RiskLevel Risk => RiskLevel.Low;

        public ICommand RefreshCommand { get; }
        public ICommand GenerateReportCommand { get; }

        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public string ChargePercent { get => _chargePercent; set => SetProperty(ref _chargePercent, value); }
        public string DesignedCapacity { get => _designedCapacity; set => SetProperty(ref _designedCapacity, value); }
        public string FullChargeCapacity { get => _fullChargeCapacity; set => SetProperty(ref _fullChargeCapacity, value); }
        public string WearLevel { get => _wearLevel; set => SetProperty(ref _wearLevel, value); }
        public string PowerState { get => _powerState; set => SetProperty(ref _powerState, value); }
        public bool HasBattery { get => _hasBattery; set => SetProperty(ref _hasBattery, value); }

        private async Task LoadAsync()
        {
            Status = "Reading battery data...";
            await Task.Run(() =>
            {
                try
                {
                    // Charge + power state
                    using (var s = new ManagementObjectSearcher("SELECT EstimatedChargeRemaining, BatteryStatus FROM Win32_Battery"))
                    {
                        var batt = s.Get().Cast<ManagementObject>().FirstOrDefault();
                        if (batt is null)
                        {
                            HasBattery = false;
                            Status = "No battery detected. This is likely a desktop PC.";
                            return;
                        }
                        HasBattery = true;
                        ChargePercent = $"{Convert.ToInt32(batt["EstimatedChargeRemaining"] ?? 0)}%";
                        var bs = Convert.ToInt32(batt["BatteryStatus"] ?? 0);
                        PowerState = bs switch
                        {
                            1 => "Discharging (on battery)",
                            2 => "On AC power",
                            3 => "Fully charged",
                            4 => "Low",
                            5 => "Critical",
                            _ => "Charging"
                        };
                    }

                    // Wear level from root\wmi
                    double designed = 0, full = 0;
                    try
                    {
                        using var ds = new ManagementObjectSearcher("root\\wmi", "SELECT DesignedCapacity FROM BatteryStaticData");
                        designed = ds.Get().Cast<ManagementObject>().Select(o => Convert.ToDouble(o["DesignedCapacity"] ?? 0)).FirstOrDefault();
                        using var fs = new ManagementObjectSearcher("root\\wmi", "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity");
                        full = fs.Get().Cast<ManagementObject>().Select(o => Convert.ToDouble(o["FullChargedCapacity"] ?? 0)).FirstOrDefault();
                    }
                    catch { /* provider may be unavailable */ }

                    if (designed > 0)
                    {
                        DesignedCapacity = $"{designed:0} mWh";
                        FullChargeCapacity = full > 0 ? $"{full:0} mWh" : "Unavailable";
                        if (full > 0)
                        {
                            var wear = Math.Max(0, (designed - full) / designed * 100.0);
                            WearLevel = $"{wear:0.0}%";
                            Status = wear < 20 ? "Battery health is good." : wear < 40 ? "Moderate wear — consider monitoring." : "High wear — battery may need replacement.";
                        }
                        else { WearLevel = "Unavailable"; Status = "Battery detected; detailed capacity provider unavailable."; }
                    }
                    else
                    {
                        DesignedCapacity = FullChargeCapacity = WearLevel = "Unavailable (WMI provider not supported)";
                        Status = "Battery detected. For a full report use 'Generate detailed report'.";
                    }
                }
                catch (Exception ex)
                {
                    Status = $"Could not read battery: {ex.Message}";
                }
            });
        }

        private void GenerateReport()
        {
            try
            {
                var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "SysAdminX_battery-report.html");
                var psi = new ProcessStartInfo("cmd.exe", $"/c powercfg /batteryreport /output \"{path}\"")
                { UseShellExecute = false, CreateNoWindow = true };
                Process.Start(psi)?.WaitForExit(8000);
                if (System.IO.File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                    Status = "Opened detailed Windows battery report.";
                }
                else Status = "Could not generate report (powercfg may need a battery present).";
            }
            catch (Exception ex) { Status = $"Report failed: {ex.Message}"; }
        }
    }
}
