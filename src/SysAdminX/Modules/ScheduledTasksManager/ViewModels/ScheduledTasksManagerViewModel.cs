using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.ScheduledTasksManager.ViewModels
{
    public class ScheduledTaskItem
    {
        public string Name { get; set; } = "";
        public string NextRun { get; set; } = "";
        public string Status { get; set; } = "";
    }

    public class ScheduledTasksManagerViewModel : ObservableObject, IModuleMetadata
    {
        private string _status = "Loading scheduled tasks...";
        private string _filter = "";
        private bool _isBusy;
        private ObservableCollection<ScheduledTaskItem> _all = new();
        private ObservableCollection<ScheduledTaskItem> _tasks = new();

        public ScheduledTasksManagerViewModel()
        {
            RefreshCommand = new RelayCommand(async () => await LoadAsync());
            OpenTaskSchedulerCommand = new RelayCommand(() =>
            {
                try { Process.Start(new ProcessStartInfo("taskschd.msc") { UseShellExecute = true }); } catch { }
            });
            _ = LoadAsync();
        }

        public string Id => "schtasks";
        public string Title => "Scheduled Tasks";
        public string IconGlyph => "\uE787";
        public string Category => "Management";
        public string Description => "View Windows scheduled tasks.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 70;
        public RiskLevel Risk => RiskLevel.Low;

        public ICommand RefreshCommand { get; }
        public ICommand OpenTaskSchedulerCommand { get; }
        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
        public ObservableCollection<ScheduledTaskItem> Tasks { get => _tasks; set => SetProperty(ref _tasks, value); }

        public string Filter
        {
            get => _filter;
            set { if (SetProperty(ref _filter, value)) ApplyFilter(); }
        }

        private async Task LoadAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            Status = "Reading scheduled tasks...";
            try
            {
                var items = await Task.Run(() =>
                {
                    var list = new System.Collections.Generic.List<ScheduledTaskItem>();
                    var psi = new ProcessStartInfo("schtasks", "/query /fo csv /nh")
                    { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
                    using var p = Process.Start(psi);
                    if (p is null) return list;
                    var outp = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(10000);
                    foreach (var line in outp.Split('\n'))
                    {
                        var cols = ParseCsvLine(line.Trim());
                        if (cols.Length >= 3 && !string.IsNullOrWhiteSpace(cols[0]) && cols[0] != "TaskName")
                            list.Add(new ScheduledTaskItem { Name = cols[0], NextRun = cols[1], Status = cols[2] });
                    }
                    return list.DistinceByName();
                });

                _all = new ObservableCollection<ScheduledTaskItem>(items);
                ApplyFilter();
                Status = $"{_all.Count} scheduled task(s).";
            }
            catch (Exception ex) { Status = $"Failed: {ex.Message}"; }
            finally { IsBusy = false; }
        }

        private void ApplyFilter()
        {
            if (string.IsNullOrWhiteSpace(Filter))
                Tasks = new ObservableCollection<ScheduledTaskItem>(_all);
            else
            {
                var q = Filter.ToLowerInvariant();
                Tasks = new ObservableCollection<ScheduledTaskItem>(_all.Where(t => t.Name.ToLowerInvariant().Contains(q)));
            }
        }

        private static string[] ParseCsvLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return Array.Empty<string>();
            return line.Split(new[] { "\",\"" }, StringSplitOptions.None)
                       .Select(s => s.Trim('"')).ToArray();
        }
    }

    internal static class TaskListExtensions
    {
        public static System.Collections.Generic.List<ScheduledTaskItem> DistinceByName(this System.Collections.Generic.List<ScheduledTaskItem> list)
            => list.GroupBy(t => t.Name).Select(g => g.First()).OrderBy(t => t.Name).ToList();
    }
}
