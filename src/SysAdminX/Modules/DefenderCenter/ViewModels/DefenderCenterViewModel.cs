using System;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.DefenderCenter.ViewModels
{
    public class DefenderCenterViewModel : ObservableObject, IModuleMetadata
    {
        private string _status = "Reading Microsoft Defender status...";
        private string _antivirusEnabled = "--";
        private string _realtimeProtection = "--";
        private string _signatureVersion = "--";
        private string _lastQuickScan = "--";
        private string _lastFullScan = "--";
        private bool _isBusy;

        public DefenderCenterViewModel()
        {
            RefreshCommand = new RelayCommand(async () => await LoadAsync());
            QuickScanCommand = new RelayCommand(() => LaunchScan("QuickScan"));
            UpdateSignaturesCommand = new RelayCommand(UpdateSignatures);
            _ = LoadAsync();
        }

        public string Id => "defender";
        public string Title => "Defender Center";
        public string IconGlyph => "\uE83D";
        public string Category => "Security";
        public string Description => "Microsoft Defender status, scan, and signature updates.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 30;
        public RiskLevel Risk => RiskLevel.Low;

        public ICommand RefreshCommand { get; }
        public ICommand QuickScanCommand { get; }
        public ICommand UpdateSignaturesCommand { get; }

        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public string AntivirusEnabled { get => _antivirusEnabled; set => SetProperty(ref _antivirusEnabled, value); }
        public string RealtimeProtection { get => _realtimeProtection; set => SetProperty(ref _realtimeProtection, value); }
        public string SignatureVersion { get => _signatureVersion; set => SetProperty(ref _signatureVersion, value); }
        public string LastQuickScan { get => _lastQuickScan; set => SetProperty(ref _lastQuickScan, value); }
        public string LastFullScan { get => _lastFullScan; set => SetProperty(ref _lastFullScan, value); }
        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

        private async Task LoadAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            Status = "Reading Microsoft Defender status...";
            await Task.Run(() =>
            {
                try
                {
                    using var s = new ManagementObjectSearcher(
                        "root\\Microsoft\\Windows\\Defender", "SELECT * FROM MSFT_MpComputerStatus");
                    var o = s.Get().Cast<ManagementObject>().FirstOrDefault();
                    if (o is null) { Status = "Defender status provider unavailable (another AV may be active)."; return; }

                    AntivirusEnabled = ToYesNo(o["AntivirusEnabled"]);
                    RealtimeProtection = ToYesNo(o["RealTimeProtectionEnabled"]);
                    SignatureVersion = o["AntivirusSignatureVersion"]?.ToString() ?? "--";
                    LastQuickScan = FormatWmiDate(o["QuickScanStartTime"]);
                    LastFullScan = FormatWmiDate(o["FullScanStartTime"]);
                    Status = "Microsoft Defender status loaded.";
                }
                catch (Exception ex) { Status = $"Could not read Defender: {ex.Message}"; }
            });
            IsBusy = false;
        }

        private void LaunchScan(string scanType)
        {
            try
            {
                Process.Start(new ProcessStartInfo("powershell.exe",
                    $"-NoProfile -Command \"Start-MpScan -ScanType {scanType}\"") { UseShellExecute = true });
                Status = $"{scanType} started in the background via Defender.";
            }
            catch (Exception ex) { Status = $"Could not start scan: {ex.Message}"; }
        }

        private void UpdateSignatures()
        {
            try
            {
                Process.Start(new ProcessStartInfo("powershell.exe",
                    "-NoProfile -Command \"Update-MpSignature\"") { UseShellExecute = true });
                Status = "Signature update requested.";
            }
            catch (Exception ex) { Status = $"Could not update signatures: {ex.Message}"; }
        }

        private static string ToYesNo(object? v) => v is not null && Convert.ToBoolean(v) ? "Enabled ✓" : "Disabled ⚠";

        private static string FormatWmiDate(object? v)
        {
            var raw = v?.ToString();
            if (string.IsNullOrWhiteSpace(raw)) return "Never";
            try { return ManagementDateTimeConverter.ToDateTime(raw).ToString("yyyy-MM-dd HH:mm"); }
            catch { return raw!; }
        }
    }
}
