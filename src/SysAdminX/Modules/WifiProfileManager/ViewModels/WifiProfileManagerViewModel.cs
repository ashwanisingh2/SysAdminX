using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.WifiProfileManager.ViewModels
{
    public class WifiProfileItem : ObservableObject
    {
        public string Name { get; set; } = "";
        public string Authentication { get; set; } = "--";
        public string Password { get; set; } = "--";
    }

    public class WifiProfileManagerViewModel : ObservableObject, IModuleMetadata
    {
        private string _status = "Load saved Wi-Fi profiles and reveal their passwords.";
        private bool _isBusy;

        public WifiProfileManagerViewModel()
        {
            Profiles = new ObservableCollection<WifiProfileItem>();
            RefreshCommand = new RelayCommand(async () => await LoadAsync());
            _ = LoadAsync();
        }

        public string Id => "wifi";
        public string Title => "Wi-Fi Profiles";
        public string IconGlyph => "\uE701";
        public string Category => "Network";
        public string Description => "Saved Wi-Fi networks and their passwords.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 60;
        public RiskLevel Risk => RiskLevel.Low;

        public ObservableCollection<WifiProfileItem> Profiles { get; }
        public ICommand RefreshCommand { get; }
        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

        private async Task LoadAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            Status = "Reading Wi-Fi profiles...";
            try
            {
                var items = await Task.Run(() =>
                {
                    var list = new System.Collections.Generic.List<WifiProfileItem>();
                    var profilesOut = RunNetsh("wlan show profiles");
                    foreach (Match m in Regex.Matches(profilesOut, @"All User Profile\s*:\s*(.+)"))
                    {
                        var name = m.Groups[1].Value.Trim();
                        var item = new WifiProfileItem { Name = name };
                        var detail = RunNetsh($"wlan show profile name=\"{name}\" key=clear");
                        var auth = Regex.Match(detail, @"Authentication\s*:\s*(.+)");
                        if (auth.Success) item.Authentication = auth.Groups[1].Value.Trim();
                        var key = Regex.Match(detail, @"Key Content\s*:\s*(.+)");
                        item.Password = key.Success ? key.Groups[1].Value.Trim() : "(none / open)";
                        list.Add(item);
                    }
                    return list;
                });

                Profiles.Clear();
                foreach (var i in items) Profiles.Add(i);
                Status = Profiles.Count == 0 ? "No saved Wi-Fi profiles found." : $"{Profiles.Count} saved profile(s).";
            }
            catch (System.Exception ex) { Status = $"Failed: {ex.Message}"; }
            finally { IsBusy = false; }
        }

        private static string RunNetsh(string args)
        {
            var psi = new ProcessStartInfo("netsh", args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using var p = Process.Start(psi);
            if (p is null) return "";
            var outp = p.StandardOutput.ReadToEnd();
            p.WaitForExit(8000);
            return outp;
        }
    }
}
