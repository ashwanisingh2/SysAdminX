using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.BsodAnalyzer.ViewModels
{
    public class CrashEntry
    {
        public string When { get; set; } = "";
        public string Source { get; set; } = "";
        public string Detail { get; set; } = "";
    }

    public class BsodAnalyzerViewModel : ObservableObject, IModuleMetadata
    {
        private string _status = "Scans crash dumps and bug-check events.";
        private string _summary = "--";
        private bool _isBusy;

        public BsodAnalyzerViewModel()
        {
            Crashes = new ObservableCollection<CrashEntry>();
            RefreshCommand = new RelayCommand(async () => await LoadAsync());
            OpenDumpFolderCommand = new RelayCommand(() =>
            {
                try
                {
                    var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump");
                    if (Directory.Exists(dir)) Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
                    else Status = "No Minidump folder found (no crashes recorded).";
                }
                catch { }
            });
            _ = LoadAsync();
        }

        public string Id => "bsod";
        public string Title => "BSOD Analyzer";
        public string IconGlyph => "\uE7BA";
        public string Category => "Diagnostics";
        public string Description => "Recent crash dumps and bug-check (blue screen) events.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 105;
        public RiskLevel Risk => RiskLevel.Low;

        public ObservableCollection<CrashEntry> Crashes { get; }
        public ICommand RefreshCommand { get; }
        public ICommand OpenDumpFolderCommand { get; }
        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public string Summary { get => _summary; set => SetProperty(ref _summary, value); }
        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

        private async Task LoadAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            Status = "Scanning for crash evidence...";
            try
            {
                var items = await Task.Run(() =>
                {
                    var list = new System.Collections.Generic.List<CrashEntry>();

                    // 1) Minidump files
                    var dumpDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump");
                    if (Directory.Exists(dumpDir))
                    {
                        foreach (var f in Directory.GetFiles(dumpDir, "*.dmp").OrderByDescending(File.GetLastWriteTime).Take(50))
                            list.Add(new CrashEntry
                            {
                                When = File.GetLastWriteTime(f).ToString("yyyy-MM-dd HH:mm"),
                                Source = "Minidump",
                                Detail = Path.GetFileName(f)
                            });
                    }

                    // 2) BugCheck events (Event ID 1001, source BugCheck)
                    try
                    {
                        using var log = new System.Diagnostics.Eventing.Reader.EventLogReader(
                            new System.Diagnostics.Eventing.Reader.EventLogQuery("System",
                                System.Diagnostics.Eventing.Reader.PathType.LogName,
                                "*[System[Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] or Provider[@Name='BugCheck']]]"));
                        System.Diagnostics.Eventing.Reader.EventRecord? rec;
                        var count = 0;
                        while ((rec = log.ReadEvent()) is not null && count < 50)
                        {
                            list.Add(new CrashEntry
                            {
                                When = rec.TimeCreated?.ToString("yyyy-MM-dd HH:mm") ?? "--",
                                Source = "BugCheck event",
                                Detail = (rec.FormatDescription() ?? "System crash recorded").Split('\n').FirstOrDefault()?.Trim() ?? "System crash"
                            });
                            count++;
                        }
                    }
                    catch { /* access or provider issue */ }

                    return list.OrderByDescending(c => c.When).ToList();
                });

                Crashes.Clear();
                foreach (var c in items) Crashes.Add(c);
                Summary = Crashes.Count == 0 ? "No crashes found 🎉" : $"{Crashes.Count} crash record(s)";
                Status = Crashes.Count == 0
                    ? "No crash dumps or bug-check events found. System looks stable."
                    : $"Found {Crashes.Count} crash record(s). Use a tool like WinDbg/BlueScreenView to analyze .dmp files.";
            }
            catch (Exception ex) { Status = $"Failed: {ex.Message}"; }
            finally { IsBusy = false; }
        }
    }
}
